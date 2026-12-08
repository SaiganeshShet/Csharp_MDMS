using System.Globalization;
using System.Text;
using System.Text.Json;
using CsvHelper;
using CsvHelper.Configuration;
using FluentValidation;
using MDMS.Application.Abstractions;
using MDMS.Application.DTOs.Imports;
using MDMS.Application.DTOs.Reads;
using MDMS.Application.Exceptions;
using MDMS.Application.Security;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ValidationException = MDMS.Application.Exceptions.ValidationException;

namespace MDMS.Infrastructure.Queries;

/// <summary>
/// Customer and meter confirmation is all-or-nothing: any preview or commit-time validation
/// failure prevents every row in the job from being written.
/// </summary>
public sealed class ImportExportService(
    MdmsDbContext db,
    IScopeService scopes,
    IReadService reads,
    UserManager<ApplicationUser> users,
    IAccountSetupNotifier notifier) : IImportExportService
{
    private const int MaximumRows = 5000;
    private const int MaximumUploadBytes = 10 * 1024 * 1024;

    public Task<CsvExportDto> ExportMetersAsync(ReadQuery filters,CancellationToken ct) =>
        ExportAsync("meters",filters,ct);

    public Task<CsvExportDto> ExportCustomersAsync(ReadQuery filters,CancellationToken ct) =>
        ExportAsync("customers",filters,ct);

    private async Task<CsvExportDto> ExportAsync(string resource,ReadQuery filters,CancellationToken ct)
    {
        var records=new List<ReadRecordDto>();
        var page=1;
        while(true)
        {
            var result=await reads.ListAsync(resource,filters with {Page=page,PageSize=200},ct);
            records.AddRange(result.Items);
            if(records.Count>=result.TotalCount||result.Items.Count==0)break;
            page++;
        }

        using var writer=new StringWriter(CultureInfo.InvariantCulture);
        using(var csv=new CsvWriter(writer,new CsvConfiguration(CultureInfo.InvariantCulture)))
        {
            if(resource=="meters")
            {
                csv.WriteField("MeterNumber");csv.WriteField("OwnerEmail");csv.WriteField("ZoneId");csv.WriteField("InstalledDate");
                csv.WriteField("TariffCategory");csv.WriteField("Address");csv.WriteField("Status");csv.WriteField("LastReadingKwh");csv.NextRecord();
                foreach(var row in records)
                {
                    csv.WriteField(Safe(row.Number??row.Name));csv.WriteField(Safe(row.Email));
                    csv.WriteField(Safe(row.ZoneId?.ToString()));csv.WriteField(Safe(row.Date?.ToString("O",CultureInfo.InvariantCulture)));
                    csv.WriteField(Safe(row.Month));csv.WriteField(Safe(row.Location));csv.WriteField(Safe(row.Status));
                    csv.WriteField(Safe(row.Value?.ToString(CultureInfo.InvariantCulture)));csv.NextRecord();
                }
            }
            else
            {
                csv.WriteField("FullName");csv.WriteField("Email");csv.WriteField("Phone");csv.WriteField("ZoneId");csv.WriteField("Status");csv.NextRecord();
                foreach(var row in records)
                {
                    csv.WriteField(Safe(row.Name));csv.WriteField(Safe(row.Email));csv.WriteField(Safe(row.Description));csv.WriteField(Safe(row.ZoneId?.ToString()));
                    csv.WriteField(Safe(row.Status));csv.NextRecord();
                }
            }
        }
        return new(new UTF8Encoding(true).GetBytes(writer.ToString()),$"{resource}-{DateTime.UtcNow:yyyyMMdd-HHmmss}.csv");
    }

    public Task<ImportPreviewDto> PreviewCustomersAsync(Stream csv,string fileName,CancellationToken ct) =>
        PreviewAsync(csv,fileName,"customers",ct);

    public Task<ImportPreviewDto> PreviewMetersAsync(Stream csv,string fileName,CancellationToken ct) =>
        PreviewAsync(csv,fileName,"meters",ct);

    private async Task<ImportPreviewDto> PreviewAsync(Stream stream,string fileName,string importType,CancellationToken ct)
    {
        var scope=await scopes.GetScopeAsync(ct);
        if(!scope.IsEnterpriseAdmin&&!scope.IsZoneAdmin)
            throw new ForbiddenException("Only EnterpriseAdmin or ZoneAdmin can import records.");
        if(!stream.CanRead)throw new ValidationException("The uploaded CSV cannot be read.");
        using var buffer=new MemoryStream();
        await stream.CopyToAsync(buffer,ct);
        if(buffer.Length==0||buffer.Length>MaximumUploadBytes)
            throw new ValidationException("The CSV must not be empty or exceed 10 MB.");
        buffer.Position=0;
        string[] headers;
        List<CsvInputRow> records;
        try{(headers,records)=ReadCsv(buffer);}
        catch(CsvHelperException){throw new ValidationException("CSV format is invalid. Check the header and quote escaping.");}
        if(records.Count>MaximumRows)throw new ValidationException($"CSV imports are limited to {MaximumRows} data rows.");
        var required=importType=="customers"
            ? new[]{"FullName","Email"}
            : scope.IsZoneAdmin
                ? new[]{"MeterNumber","OwnerEmail","InstalledDate","TariffCategory","Address"}
                : new[]{"MeterNumber","OwnerEmail","ZoneId","InstalledDate","TariffCategory","Address"};
        var missing=required.Where(h=>!headers.Contains(h,StringComparer.OrdinalIgnoreCase)).ToArray();
        if(missing.Length>0&&records.Count==0)
            records.Add(new CsvInputRow(2,new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase)));

        var errors=records.ToDictionary(r=>r.RowNumber,_=>new List<string>());
        if(missing.Length>0)
            foreach(var row in records)errors[row.RowNumber].Add($"Missing required columns: {string.Join(", ",missing)}.");

        Guid? zoneAdminZone=scope.IsZoneAdmin?await CallerZoneAsync(scope,ct):null;
        if(importType=="customers")
            await ValidateCustomers(records,errors,scope,zoneAdminZone,ct);
        else
            await ValidateMeters(records,errors,scope,zoneAdminZone,ct);

        var job=new ImportJob
        {
            Id=Guid.NewGuid(),ImportType=importType,FileName=Path.GetFileName(fileName)[..Math.Min(Path.GetFileName(fileName).Length,260)],
            UploadedByUserId=scope.UserId,ZoneId=zoneAdminZone,Status=ImportJobStatus.Pending,TotalRows=records.Count,
            CreatedUtc=DateTime.UtcNow
        };
        db.ImportJobs.Add(job);
        var results=new List<ImportRowResultDto>();
        var validRows=0;
        var invalidRows=0;
        foreach(var row in records)
        {
            var error=errors[row.RowNumber].Count==0?null:string.Join(" ",errors[row.RowNumber]);
            var payload=JsonSerializer.Serialize(row.Fields);
            if(payload.Length>2000){error=JoinError(error,"Row data exceeds 2000 characters.");}
            if(error is {Length:>1000})error=error[..1000];
            if(error is null)validRows++;else invalidRows++;
            var entity=new ImportJobRow{Id=Guid.NewGuid(),ImportJobId=job.Id,RowNumber=row.RowNumber,
                MeterNumber=importType=="meters"?Get(row.Fields,"MeterNumber"):null,
                Status=error is null?ImportRowStatus.Pending:ImportRowStatus.Failed,ErrorMessage=error,RawData=payload[..Math.Min(payload.Length,2000)]};
            db.ImportJobRows.Add(entity);
            results.Add(new(row.RowNumber,entity.Status.ToString(),entity.ErrorMessage));
        }
        if(records.Count==0&&missing.Length==0)
        {
            job.FailureCount=1;job.TotalRows=1;
            var errorRow=new ImportJobRow{Id=Guid.NewGuid(),ImportJobId=job.Id,RowNumber=2,Status=ImportRowStatus.Failed,
                ErrorMessage="CSV contains no data rows.",RawData="{}"};
            db.ImportJobRows.Add(errorRow);results.Add(new(2,errorRow.Status.ToString(),errorRow.ErrorMessage));
            invalidRows=1;
        }
        job.SuccessCount=validRows;
        job.FailureCount=invalidRows;
        await AddAudit(scope,"PreviewImport",importType,job.Id,$"Rows={job.TotalRows}; Invalid={job.FailureCount}");
        await db.SaveChangesAsync(ct);
        return new(job.Id,importType,job.TotalRows,job.SuccessCount,job.FailureCount,results);
    }

    private static (string[] Headers,List<CsvInputRow> Rows) ReadCsv(Stream stream)
    {
        using var text=new StreamReader(stream,Encoding.UTF8,true,1024,leaveOpen:true);
        using var csv=new CsvReader(text,new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord=true,
            MissingFieldFound=null,
            HeaderValidated=null,
            PrepareHeaderForMatch=args=>args.Header.Trim()
        });
        if(!csv.Read())return([],[]);
        csv.ReadHeader();
        var headers=(csv.HeaderRecord??[]).Select(h=>h.Trim()).ToArray();
        var rows=new List<CsvInputRow>();
        var line=1;
        while(csv.Read())
        {
            line++;
            var fields=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            for(var i=0;i<headers.Length;i++)
                fields[headers[i].Trim()]=csv.GetField(i)?.Trim()??string.Empty;
            rows.Add(new CsvInputRow(line,fields));
        }
        return(headers,rows);
    }

    private async Task ValidateCustomers(List<CsvInputRow> rows,Dictionary<int,List<string>> errors,
        ScopeContext scope,Guid? zoneAdminZone,CancellationToken ct)
    {
        var emails=await db.Users.AsNoTracking().Select(u=>u.NormalizedEmail).ToListAsync(ct);
        var seen=new HashSet<string>(emails.Where(x=>x is not null)!,StringComparer.OrdinalIgnoreCase);
        foreach(var row in rows)
        {
            var fullName=Get(row.Fields,"FullName");var email=Get(row.Fields,"Email");var phone=Get(row.Fields,"Phone");
            if(string.IsNullOrWhiteSpace(fullName))errors[row.RowNumber].Add("FullName is required.");
            else if(fullName.Length>150)errors[row.RowNumber].Add("FullName exceeds 150 characters.");
            if(string.IsNullOrWhiteSpace(email)||!IsEmail(email))errors[row.RowNumber].Add("Email is missing or invalid.");
            else if(!seen.Add(email.ToUpperInvariant()))errors[row.RowNumber].Add("Email is duplicated in this file or already exists.");
            if(phone.Length>30)errors[row.RowNumber].Add("Phone exceeds 30 characters.");
            Guid? zone=zoneAdminZone;
            var zoneText=Get(row.Fields,"ZoneId");
            if(scope.IsZoneAdmin&&!string.IsNullOrWhiteSpace(zoneText))
            {
                if(!Guid.TryParse(zoneText,out var submittedZone))errors[row.RowNumber].Add("ZoneId must be a GUID when provided.");
                else if(submittedZone!=zoneAdminZone)errors[row.RowNumber].Add("ZoneAdmin imports are restricted to their assigned zone.");
            }
            if(scope.IsEnterpriseAdmin)
            {
                if(!Guid.TryParse(Get(row.Fields,"ZoneId"),out var parsed))errors[row.RowNumber].Add("ZoneId is required and must be a GUID for EnterpriseAdmin imports.");
                else zone=parsed;
            }
            if(zone.HasValue&&!await db.Zones.AnyAsync(z=>z.Id==zone.Value&&z.Status==ZoneStatus.Active,ct))
                errors[row.RowNumber].Add("Zone does not exist or is inactive.");
        }
    }

    private async Task ValidateMeters(List<CsvInputRow> rows,Dictionary<int,List<string>> errors,
        ScopeContext scope,Guid? zoneAdminZone,CancellationToken ct)
    {
        var meterNumbers=await db.Meters.AsNoTracking().Select(m=>m.MeterNumber).ToListAsync(ct);
        var seen=new HashSet<string>(meterNumbers,StringComparer.OrdinalIgnoreCase);
        foreach(var row in rows)
        {
            var number=Get(row.Fields,"MeterNumber");var ownerEmail=Get(row.Fields,"OwnerEmail");
            var zoneText=Get(row.Fields,"ZoneId");Guid? zone=zoneAdminZone;
            if(string.IsNullOrWhiteSpace(number))errors[row.RowNumber].Add("MeterNumber is required.");
            else if(number.Length>64)errors[row.RowNumber].Add("MeterNumber exceeds 64 characters.");
            else if(!seen.Add(number))errors[row.RowNumber].Add("MeterNumber is duplicated in this file or already exists.");
            if(!IsEmail(ownerEmail))errors[row.RowNumber].Add("OwnerEmail is missing or invalid.");
            if(scope.IsEnterpriseAdmin)
            {
                if(!Guid.TryParse(zoneText,out var parsed))errors[row.RowNumber].Add("ZoneId must be a GUID.");
                else zone=parsed;
            }
            else if(!string.IsNullOrWhiteSpace(zoneText))
            {
                if(!Guid.TryParse(zoneText,out var submitted))
                    errors[row.RowNumber].Add("ZoneId must be a GUID when provided.");
                else if(submitted!=zoneAdminZone)
                    errors[row.RowNumber].Add("ZoneAdmin imports are restricted to their assigned zone.");
            }
            if(!DateTime.TryParse(Get(row.Fields,"InstalledDate"),CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out _))
                errors[row.RowNumber].Add("InstalledDate must be a valid date.");
            if(string.IsNullOrWhiteSpace(Get(row.Fields,"TariffCategory"))||Get(row.Fields,"TariffCategory").Length>64)
                errors[row.RowNumber].Add("TariffCategory is required and limited to 64 characters.");
            if(string.IsNullOrWhiteSpace(Get(row.Fields,"Address"))||Get(row.Fields,"Address").Length>300)
                errors[row.RowNumber].Add("Address is required and limited to 300 characters.");
            if(zone.HasValue&&!await db.Zones.AnyAsync(z=>z.Id==zone.Value&&z.Status==ZoneStatus.Active,ct))
                errors[row.RowNumber].Add("Zone does not exist or is inactive.");
            var owner=await users.Users.AsNoTracking().Where(u=>u.NormalizedEmail==ownerEmail.ToUpperInvariant()).Select(u=>new{u.Id,u.ZoneId,u.Role,u.Status}).SingleOrDefaultAsync(ct);
            if(owner is null||owner.Role!=UserRole.EndUser||owner.Status!=UserStatus.Active)
                errors[row.RowNumber].Add("OwnerEmail must reference an active customer.");
            else if(zone.HasValue&&owner.ZoneId!=zone)
                errors[row.RowNumber].Add("Meter zone must match the referenced customer's zone.");
        }
    }

    public async Task<ImportConfirmDto> ConfirmAsync(Guid jobId,CancellationToken ct)
    {
        var scope=await scopes.GetScopeAsync(ct);
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        var job=await db.ImportJobs.Include(j=>j.Rows).SingleOrDefaultAsync(j=>j.Id==jobId,ct)
            ??throw new NotFoundException("Import job not found.");
        if(job.UploadedByUserId!=scope.UserId)throw new ForbiddenException("Only the user who previewed this import can confirm it.");
        if(job.Status!=ImportJobStatus.Pending)throw new ConflictException("This import job has already been processed.");
        if(scope.IsZoneAdmin&&(!job.ZoneId.HasValue||!scope.AllowedZoneIds.Contains(job.ZoneId.Value)))
            throw new ForbiddenException("Import job is outside your assigned zone.");
        if(job.Rows.Any(r=>r.Status==ImportRowStatus.Failed))
        {
            job.Status=ImportJobStatus.Failed;job.CompletedUtc=DateTime.UtcNow;
            await AddAudit(scope,"ConfirmImportRejected",job.ImportType,job.Id,"InvalidRowsPresent");
            await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
            throw new ConflictException("Import is all-or-nothing. Fix all invalid rows and upload the CSV again before confirming.");
        }

        var changedRows=new List<(ImportJobRow Row,string Error)>();
        foreach(var row in job.Rows.OrderBy(r=>r.RowNumber))
        {
            var fields=JsonSerializer.Deserialize<Dictionary<string,string>>(row.RawData??"{}")??new Dictionary<string,string>();
            if(job.ImportType=="customers")
            {
                var email=Get(fields,"Email");
                var zoneId=scope.IsEnterpriseAdmin&&Guid.TryParse(Get(fields,"ZoneId"),out var enterpriseZone)?enterpriseZone:job.ZoneId;
                if(await users.Users.AnyAsync(u=>u.NormalizedEmail==email.ToUpperInvariant(),ct))
                    changedRows.Add((row,$"Email in row {row.RowNumber} was added after preview."));
                else if(!zoneId.HasValue||!await db.Zones.AnyAsync(z=>z.Id==zoneId.Value&&z.Status==ZoneStatus.Active,ct))
                    changedRows.Add((row,$"Zone in row {row.RowNumber} no longer exists or is active."));
            }
            else if(job.ImportType=="meters")
            {
                var ownerEmail=Get(fields,"OwnerEmail");
                var zoneId=scope.IsEnterpriseAdmin&&Guid.TryParse(Get(fields,"ZoneId"),out var enterpriseZone)?enterpriseZone:job.ZoneId;
                var owner=await users.Users.AsNoTracking().SingleOrDefaultAsync(u=>u.NormalizedEmail==ownerEmail.ToUpperInvariant(),ct);
                if(await db.Meters.AnyAsync(m=>m.MeterNumber==Get(fields,"MeterNumber"),ct))
                    changedRows.Add((row,$"Meter number in row {row.RowNumber} was added after preview."));
                else if(!zoneId.HasValue||!await db.Zones.AnyAsync(z=>z.Id==zoneId.Value&&z.Status==ZoneStatus.Active,ct))
                    changedRows.Add((row,$"Zone in row {row.RowNumber} no longer exists or is active."));
                else if(owner is null||owner.Role!=UserRole.EndUser||owner.Status!=UserStatus.Active||owner.ZoneId!=zoneId)
                    changedRows.Add((row,$"Customer reference or zone in row {row.RowNumber} changed after preview."));
            }
            else throw new ConflictException("Unsupported import type.");
        }
        if(changedRows.Count>0)
        {
            foreach(var changed in changedRows)
            {
                changed.Row.Status=ImportRowStatus.Failed;
                changed.Row.ErrorMessage=changed.Error;
            }
            job.Status=ImportJobStatus.Failed;
            job.SuccessCount=0;
            job.FailureCount=changedRows.Count;
            job.CompletedUtc=DateTime.UtcNow;
            await AddAudit(scope,"ConfirmImportRejected",job.ImportType,job.Id,$"ChangedRows={changedRows.Count}");
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            throw new ConflictException("Import is all-or-nothing. Data changed after preview; download the updated error report and upload a fresh CSV.");
        }

        var setupEmails=new List<ApplicationUser>();
        foreach(var row in job.Rows.OrderBy(r=>r.RowNumber))
        {
            if(string.IsNullOrWhiteSpace(row.RawData))throw new ConflictException($"Row {row.RowNumber} has no preview data.");
            var fields=JsonSerializer.Deserialize<Dictionary<string,string>>(row.RawData)??throw new ConflictException($"Row {row.RowNumber} preview data is invalid.");
            if(job.ImportType=="customers")
            {
                var email=Get(fields,"Email");var zoneId=scope.IsEnterpriseAdmin?Guid.Parse(Get(fields,"ZoneId")):job.ZoneId!.Value;
                if(await users.Users.AnyAsync(u=>u.NormalizedEmail==email.ToUpperInvariant(),ct))
                    throw new ConflictException($"Email in row {row.RowNumber} was added after preview. Upload a fresh CSV.");
                var user=new ApplicationUser{Id=Guid.NewGuid(),UserName=email,NormalizedUserName=users.NormalizeName(email),Email=email,
                    NormalizedEmail=users.NormalizeEmail(email),EmailConfirmed=true,FullName=Get(fields,"FullName"),Phone=Nullable(Get(fields,"Phone")),
                    Role=UserRole.EndUser,ZoneId=zoneId,Status=UserStatus.Active,CreatedUtc=DateTime.UtcNow};
                var create=await users.CreateAsync(user);
                if(!create.Succeeded)throw new ConflictException($"Customer row {row.RowNumber} could not be created because account data changed after preview.");
                var addRole=await users.AddToRoleAsync(user,UserRole.EndUser.ToString());
                if(!addRole.Succeeded)throw new InvalidOperationException("Could not assign the EndUser role.");
                setupEmails.Add(user);
                await AddAudit(scope,"Create","Customer",user.Id,$"ImportJobId={job.Id}");
            }
            else if(job.ImportType=="meters")
            {
                var ownerEmail=Get(fields,"OwnerEmail");var zoneId=Guid.Parse(scope.IsEnterpriseAdmin?Get(fields,"ZoneId"):job.ZoneId!.Value.ToString());
                var owner=await users.Users.SingleOrDefaultAsync(u=>u.NormalizedEmail==ownerEmail.ToUpperInvariant(),ct);
                if(owner is null||owner.Role!=UserRole.EndUser||owner.Status!=UserStatus.Active||owner.ZoneId!=zoneId)
                    throw new ConflictException($"Customer reference in row {row.RowNumber} changed after preview. Upload a fresh CSV.");
                var number=Get(fields,"MeterNumber");
                if(await db.Meters.AnyAsync(m=>m.MeterNumber==number,ct))
                    throw new ConflictException($"MeterNumber in row {row.RowNumber} was added after preview. Upload a fresh CSV.");
                db.Meters.Add(new Meter{Id=Guid.NewGuid(),MeterNumber=number,OwnerId=owner.Id,ZoneId=zoneId,Status=MeterStatus.Active,
                    InstalledDate=DateTime.Parse(Get(fields,"InstalledDate"),CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal).ToUniversalTime(),
                    TariffCategory=Get(fields,"TariffCategory"),Address=Get(fields,"Address")});
                await AddAudit(scope,"Create","Meter",db.Meters.Local.Last().Id,$"ImportJobId={job.Id}");
            }
            else throw new ConflictException("Unsupported import type.");
            row.Status=ImportRowStatus.Imported;
        }
        job.Status=ImportJobStatus.Completed;job.SuccessCount=job.Rows.Count;job.FailureCount=0;job.CompletedUtc=DateTime.UtcNow;
        await AddAudit(scope,"ConfirmImport",job.ImportType,job.Id,$"Rows={job.SuccessCount}; Outcome=Completed");
        try{await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);}
        catch(DbUpdateException){await tx.RollbackAsync(ct);throw new ConflictException("Import could not be committed because records changed after preview. No rows were imported.");}
        foreach(var user in setupEmails)
        {
            var token=await users.GeneratePasswordResetTokenAsync(user);
            await notifier.SendAsync(user.Email!,user.FullName,token,ct);
        }
        return new(job.Id,job.Status.ToString(),job.SuccessCount);
    }

    public async Task<CsvExportDto> ExportErrorsAsync(Guid jobId,CancellationToken ct)
    {
        var scope=await scopes.GetScopeAsync(ct);
        var job=await db.ImportJobs.Include(j=>j.Rows).SingleOrDefaultAsync(j=>j.Id==jobId,ct)
            ??throw new NotFoundException("Import job not found.");
        if(job.UploadedByUserId!=scope.UserId)throw new ForbiddenException("Import job is outside your access scope.");
        using var writer=new StringWriter(CultureInfo.InvariantCulture);
        using(var csv=new CsvWriter(writer,new CsvConfiguration(CultureInfo.InvariantCulture)))
        {
            csv.WriteField("RowNumber");csv.WriteField("Status");csv.WriteField("Error");csv.WriteField("SourceRow");csv.NextRecord();
            foreach(var row in job.Rows.Where(r=>r.Status==ImportRowStatus.Failed))
            {
                csv.WriteField(row.RowNumber);csv.WriteField(Safe(row.Status.ToString()));csv.WriteField(Safe(row.ErrorMessage));
                csv.WriteField(Safe(row.RawData));csv.NextRecord();
            }
        }
        return new(new UTF8Encoding(true).GetBytes(writer.ToString()),$"import-errors-{jobId:N}.csv");
    }

    public Task<BulkActionResultDto> BulkDeactivateMetersAsync(BulkActionRequest request,CancellationToken ct) =>
        BulkDeactivateAsync(request,"meters",ct);

    public Task<BulkActionResultDto> BulkDeactivateCustomersAsync(BulkActionRequest request,CancellationToken ct) =>
        BulkDeactivateAsync(request,"customers",ct);

    private async Task<BulkActionResultDto> BulkDeactivateAsync(BulkActionRequest request,string resource,CancellationToken ct)
    {
        if(request.Ids is null||request.Ids.Count==0||request.Ids.Count>500)throw new ValidationException("Provide between 1 and 500 record IDs.");
        var scope=await scopes.GetScopeAsync(ct);
        if(!scope.IsEnterpriseAdmin&&!scope.IsZoneAdmin)throw new ForbiddenException("Bulk deactivation requires an administrator role.");
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        var outcomes=new List<BulkRecordOutcomeDto>();
        foreach(var id in request.Ids.Distinct())
        {
            if(resource=="meters")
            {
                var meter=await db.Meters.SingleOrDefaultAsync(m=>m.Id==id,ct);
                if(meter is null){outcomes.Add(new(id,"NotFound","Meter not found."));continue;}
                if(!scope.IsEnterpriseAdmin&&!scope.AllowedZoneIds.Contains(meter.ZoneId)){outcomes.Add(new(id,"Forbidden","Meter is outside your assigned zone."));continue;}
                if(meter.Status==MeterStatus.Inactive){outcomes.Add(new(id,"Unchanged","Meter is already deactivated."));continue;}
                meter.Status=MeterStatus.Inactive;
            }
            else
            {
                var customer=await users.Users.SingleOrDefaultAsync(u=>u.Id==id,ct);
                if(customer is null||customer.Role!=UserRole.EndUser){outcomes.Add(new(id,"NotFound","Customer not found."));continue;}
                if(!scope.IsEnterpriseAdmin&&(!customer.ZoneId.HasValue||!scope.AllowedZoneIds.Contains(customer.ZoneId.Value))){outcomes.Add(new(id,"Forbidden","Customer is outside your assigned zone."));continue;}
                if(customer.Status==UserStatus.Deactivated){outcomes.Add(new(id,"Unchanged","Customer is already deactivated."));continue;}
                customer.Status=UserStatus.Deactivated;
            }
            outcomes.Add(new(id,"Deactivated",null));
            await AddAudit(scope,"Deactivate",resource=="meters"?"Meter":"Customer",id,$"BulkAction={resource}");
        }
        var succeeded=outcomes.Count(x=>x.Status=="Deactivated");var failed=outcomes.Count(x=>x.Status is "NotFound" or "Forbidden");
        await AddAudit(scope,"BulkDeactivate",resource,Guid.NewGuid(),$"Requested={request.Ids.Distinct().Count()}; Succeeded={succeeded}; Failed={failed}");
        try{await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);}
        catch(DbUpdateConcurrencyException){await tx.RollbackAsync(ct);throw new ConflictException("One or more records changed during bulk deactivation. No changes were saved.");}
        return new(succeeded,failed,outcomes);
    }

    private async Task<Guid> CallerZoneAsync(ScopeContext scope,CancellationToken ct)
    {
        var zoneId=await users.Users.Where(u=>u.Id==scope.UserId).Select(u=>u.ZoneId).SingleOrDefaultAsync(ct);
        if(!zoneId.HasValue||!scope.AllowedZoneIds.Contains(zoneId.Value))throw new ForbiddenException("ZoneAdmin has no assigned zone.");
        return zoneId.Value;
    }

    private async Task AddAudit(ScopeContext scope,string action,string resource,Guid id,string? metadata)
    {
        db.AuditLogs.Add(new AuditLog{Id=Guid.NewGuid(),ActorUserId=scope.UserId,Action=action,Resource=resource,
            ResourceId=id.ToString(),Outcome="Success",Metadata=metadata,TimestampUtc=DateTime.UtcNow});
        await Task.CompletedTask;
    }

    private static string Safe(string? value)
    {
        if(string.IsNullOrEmpty(value))return string.Empty;
        return value[0] is '=' or '+' or '-' or '@' ? "'"+value : value;
    }

    private static string Get(IReadOnlyDictionary<string,string> fields,string key) =>
        fields.TryGetValue(key,out var value)?value.Trim():string.Empty;

    private static string? Nullable(string value)=>string.IsNullOrWhiteSpace(value)?null:value;
    private static bool IsEmail(string email)=>email.Length<=256&&System.Net.Mail.MailAddress.TryCreate(email,out var parsed)&&parsed.Address==email;
    private static string JoinError(string? first,string second)=>string.IsNullOrWhiteSpace(first)?second:$"{first} {second}";
    private sealed record CsvInputRow(int RowNumber,Dictionary<string,string> Fields);
}


