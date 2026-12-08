using System.Text.Json;
using MDMS.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.ViewComponents;

public sealed class NotificationsViewComponent(NotificationsApiClient notifications) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(CancellationToken ct)
    {
        var result=await notifications.ListLatestAsync(ct);
        var entries=new List<NotificationMenuItem>();
        if(result.Succeeded&&result.Value is { } root)
        {
            var items=root.ValueKind==JsonValueKind.Array?root:root.TryGetProperty("items",out var list)?list:default;
            if(items.ValueKind==JsonValueKind.Array)
                foreach(var item in items.EnumerateArray())
                {
                    var id=Get(item,"id");var message=Get(item,"message")??Get(item,"description")??"Notification";
                    var isRead=bool.TryParse(Get(item,"isRead"),out var read)&&read;
                    if(Guid.TryParse(id,out var guid))entries.Add(new(guid,message,!isRead));
                }
        }
        return View(new NotificationMenuModel(entries.Count(x=>x.Unread),entries));
    }
    private static string? Get(JsonElement item,string name)=>item.ValueKind==JsonValueKind.Object&&item.TryGetProperty(name,out var value)?value.ToString():null;
}
public sealed record NotificationMenuItem(Guid Id,string Message,bool Unread);
public sealed record NotificationMenuModel(int UnreadCount,IReadOnlyList<NotificationMenuItem> Items);
