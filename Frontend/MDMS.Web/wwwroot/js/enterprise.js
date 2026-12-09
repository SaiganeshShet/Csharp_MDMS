(() => {
    const read = id => { const node = document.getElementById(id); if (!node) return null; try { return JSON.parse(node.textContent); } catch { return null; } };
    const canvas = (id, config) => { const node = document.getElementById(id); if (node && window.Chart) new Chart(node, config); };
    const dashboard = read("zoneConsumptionData");
    if (dashboard?.length) canvas("zoneConsumptionChart", { type: "bar", data: { labels: dashboard.map(x => x.zoneName), datasets: [{ label: "Consumption (kWh)", data: dashboard.map(x => x.consumptionKwh), backgroundColor: "#1683a8", borderRadius: 6 }] }, options: { responsive: true, maintainAspectRatio: false, plugins: { legend: { display: false } }, scales: { y: { beginAtZero: true } } } });
    const comparison = read("comparisonData");
    if (comparison) canvas("comparisonChart", { type: "bar", data: { labels: comparison.labels, datasets: comparison.zoneNames.map((name, i) => ({ label: name, data: comparison.values[i], borderRadius: 4 })) }, options: { responsive: true, maintainAspectRatio: false, scales: { x: { stacked: false }, y: { beginAtZero: true } } } });
    const meterChart = read("meterZoneData");
    if (meterChart) canvas("meterZoneChart", { type: "bar", data: { labels: meterChart.zoneNames, datasets: [{ label: "Consumption (kWh)", data: meterChart.values.map(x => x.reduce((a, b) => a + b, 0)), backgroundColor: "#1683a8", borderRadius: 5 }] }, options: { responsive: true, maintainAspectRatio: false, plugins: { legend: { display: false } }, scales: { y: { beginAtZero: true } } } });
    const counts = read("userStatusData");
    if (counts) canvas("userStatusChart", { type: "doughnut", data: { labels: ["Active", "Deactivated"], datasets: [{ data: [counts.active.reduce((a, b) => a + b, 0), counts.deactivated.reduce((a, b) => a + b, 0)], backgroundColor: ["#1f9d73", "#a9b6c4"], borderWidth: 0 }] }, options: { responsive: true, maintainAspectRatio: false, plugins: { legend: { position: "bottom" } } } });
    const mapElement = document.getElementById("enterpriseMap"), zones = read("enterpriseMapZones");
    if (mapElement && zones && window.L) {
        const coords = zones.filter(z => z.latitude != null && z.longitude != null), center = coords.length ? [coords[0].latitude, coords[0].longitude] : [20.5937, 78.9629];
        const map = L.map(mapElement).setView(center, coords.length > 1 ? 5 : 6);
        L.tileLayer("https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png", { maxZoom: 18, attribution: "&copy; OpenStreetMap contributors" }).addTo(map);
        const bounds = [];
        coords.forEach(zone => { const point = [zone.latitude, zone.longitude]; bounds.push(point); L.marker(point).addTo(map).bindTooltip(zone.name).on("click", async () => { const panel = document.getElementById("mapSummary"); panel.textContent = "Loading zone summary…"; try { const response = await fetch(`/enterprise/map/zones/${zone.id}/summary`, { headers: { Accept: "application/json" } }); if (!response.ok) throw new Error(); const s = await response.json(); panel.textContent = `${s.name} · ${s.customerCount} customers · ${Number(s.monthlyConsumptionKwh).toLocaleString(undefined, { maximumFractionDigits: 1 })} kWh this month · ${s.criticalAlertCount} critical alerts`; } catch { panel.textContent = "Could not load this zone summary."; } }); });
        if (bounds.length > 1) map.fitBounds(bounds, { padding: [24, 24] });
    }
})();
