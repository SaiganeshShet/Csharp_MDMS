(() => {
    const root = document.documentElement;
    const themeKey = "mdms-theme";
    const languageKey = "mdms-layout-language";
    const savedTheme = localStorage.getItem(themeKey);
    if (savedTheme === "dark" || savedTheme === "light") root.setAttribute("data-bs-theme", savedTheme);
    document.getElementById("themeToggle")?.addEventListener("click", () => {
        const next = root.getAttribute("data-bs-theme") === "dark" ? "light" : "dark";
        root.setAttribute("data-bs-theme", next);
        localStorage.setItem(themeKey, next);
    });
    const language = document.getElementById("languageSelect");
    const savedLanguage = localStorage.getItem(languageKey);
    if (language && savedLanguage && [...language.options].some(x => x.value === savedLanguage)) language.value = savedLanguage;
    language?.addEventListener("change", () => {
        root.lang = language.value;
        localStorage.setItem(languageKey, language.value);
    });
    if (language) root.lang = language.value;

    const setQuery = (updates, form) => {
        const url = new URL(window.location.href);
        if (form) {
            for (const [key, value] of new FormData(form).entries()) {
                if (typeof value === "string" && value.length) url.searchParams.set(key, value);
                else url.searchParams.delete(key);
            }
        }
        for (const [key, value] of Object.entries(updates)) url.searchParams.set(key, value);
        window.location.assign(url.toString());
    };

    document.querySelectorAll("[data-data-table]").forEach(table => {
        const loading = table.querySelector("[data-table-loading]");
        const searchForm = table.querySelector("[data-table-search]");
        const showLoading = () => loading?.classList.remove("d-none");
        let debounce;
        searchForm?.addEventListener("input", event => {
            if (event.target.name !== "search") return;
            clearTimeout(debounce);
            debounce = setTimeout(() => searchForm.requestSubmit(), 350);
        });
        searchForm?.addEventListener("submit", event => {
            event.preventDefault();
            showLoading();
            setQuery({ page: "1" }, searchForm);
        });
        table.querySelectorAll("[data-table-sort]").forEach(button => button.addEventListener("click", () => {
            showLoading();
            setQuery({ sort: button.dataset.tableSort, sortDir: button.dataset.sortDir || "asc", page: "1" });
        }));
        table.querySelectorAll("[data-table-page]").forEach(button => button.addEventListener("click", () => {
            if (button.closest(".disabled")) return;
            showLoading();
            setQuery({ page: button.dataset.tablePage });
        }));
        const all = table.querySelector("[data-select-all]");
        const rows = [...table.querySelectorAll("[data-row-select]")];
        const bulk = table.querySelector("[data-bulk-action]");
        const updateSelection = () => {
            const selected = rows.filter(x => x.checked);
            if (bulk) {
                bulk.disabled = selected.length === 0;
                bulk.querySelector("[data-selected-count]").textContent = String(selected.length);
            }
            if (all) all.checked = rows.length > 0 && selected.length === rows.length;
        };
        all?.addEventListener("change", () => { rows.forEach(x => x.checked = all.checked); updateSelection(); });
        rows.forEach(x => x.addEventListener("change", updateSelection));
        bulk?.addEventListener("click", async () => {
            const ids = rows.filter(x => x.checked).map(x => x.value);
            if (!ids.length || !bulk.dataset.url) return;
            if (!window.confirm(`Deactivate ${ids.length} selected meter(s)?`)) return;
            bulk.disabled = true;
            try {
                const token = table.querySelector('[data-antiforgery-token] input[name="__RequestVerificationToken"]')?.value;
                const response = await fetch(bulk.dataset.url, { method: "POST", headers: { "Content-Type": "application/json", ...(token ? { "RequestVerificationToken": token } : {}) }, body: JSON.stringify({ ids }) });
                if (!response.ok) throw new Error("Bulk action failed");
                const outcomes = await response.json();
                window.alert(outcomes.map(x => `${x.record}: ${x.outcome}${x.detail ? ` — ${x.detail}` : ""}`).join("\n"));
                window.location.reload();
            } catch { bulk.disabled = false; window.MdmsUi?.toast("The selected action could not be completed.", "danger"); }
        });
    });

    document.querySelectorAll("[data-password-toggle]").forEach(button => button.addEventListener("click", () => {
        const field = document.getElementById(button.dataset.passwordToggle);
        if (!field) return;
        const visible = field.type === "text";
        field.type = visible ? "password" : "text";
        button.textContent = visible ? "Show" : "Hide";
        button.setAttribute("aria-label", visible ? "Show password" : "Hide password");
    }));

    const confirmElement = document.querySelector("[data-confirm-dialog]");
    const confirmModal = confirmElement && window.bootstrap ? bootstrap.Modal.getOrCreateInstance(confirmElement) : null;
    let confirmAction;
    const confirmMessage = confirmElement?.querySelector("[data-confirm-dialog-message]");
    const acceptConfirm = confirmElement?.querySelector("[data-confirm-dialog-accept]");
    document.addEventListener("click", event => {
        const link = event.target.closest("a[data-confirm]");
        const trigger = event.target.closest("[data-confirm-trigger]");
        if (link?.dataset.confirm === "false") return;
        if (!link && !trigger) return;
        event.preventDefault();
        confirmAction = () => { if (link) window.location.assign(link.href); else if (trigger?.dataset.confirmUrl) window.location.assign(trigger.dataset.confirmUrl); };
        if (confirmMessage) confirmMessage.textContent = link?.dataset.confirmMessage || trigger?.dataset.confirmMessage || "Are you sure you want to continue?";
        confirmModal?.show();
    });
    document.addEventListener("submit", event => {
        const form = event.target.closest("form[data-confirm]");
        if (!form || form.dataset.confirmed === "true") return;
        event.preventDefault();
        confirmAction = () => { form.dataset.confirmed = "true"; form.requestSubmit(); };
        if (confirmMessage) confirmMessage.textContent = form.dataset.confirmMessage || "Are you sure you want to continue?";
        confirmModal?.show();
    });
    acceptConfirm?.addEventListener("click", () => { const action = confirmAction; confirmAction = null; confirmModal?.hide(); action?.(); });

    const normalizeSeries = data => {
        const labels = data?.labels || data?.Labels || data?.trend?.map(x => x.periodUtc || x.PeriodUtc || x.date || x.Date) || [];
        const values = data?.currentValues || data?.CurrentValues || data?.values || data?.Values || data?.trend?.map(x => x.consumption ?? x.Consumption ?? x.value ?? x.Value) || [];
        const previousValues = data?.previousValues || data?.PreviousValues || [];
        return { labels, values, previousValues, previousLabel: data?.previousLabel || data?.PreviousLabel || "Previous period" };
    };
    document.querySelectorAll("[data-chart-card]").forEach(card => {
        const canvas = card.querySelector("[data-chart-canvas]");
        const loading = card.querySelector("[data-chart-loading]");
        const error = card.querySelector("[data-chart-error]");
        const chartWrap = card.querySelector(".chart-canvas-wrap");
        const endpoint = card.dataset.endpoint;
        const range = card.querySelector("[data-time-range]");
        let chart;
        const render = series => {
            if (!canvas || !window.Chart) return;
            chart?.destroy();
            const datasets = [{ label: "Current period", data: series.values, borderColor: "#1683a8", backgroundColor: "rgba(22,131,168,.12)", fill: series.previousValues?.length ? false : true, tension: .32, pointRadius: 2 }];
            if (series.previousValues?.length) datasets.push({ label: series.previousLabel || "Previous period", data: series.previousValues, borderColor: "#a9b6c4", backgroundColor: "rgba(169,182,196,.08)", borderDash: [6,4], fill: false, tension: .32, pointRadius: 2 });
            chart = new Chart(canvas, { type: "line", data: { labels: series.labels, datasets }, options: { responsive: true, maintainAspectRatio: false, plugins: { legend: { display: datasets.length > 1 } }, scales: { y: { beginAtZero: true } } } });
        };
        const initial = card.querySelector("[data-chart-initial]");
        if (initial) { try { const data = JSON.parse(initial.textContent); if (data.labels?.length) render(data); } catch { /* Start with an empty chart until fetched. */ } }
        const load = async period => {
            if (!endpoint) return;
            loading?.classList.remove("d-none"); error?.classList.add("d-none"); if (chartWrap) chartWrap.classList.add("opacity-25");
            const url = new URL(endpoint, window.location.origin); url.searchParams.set("period", period);
            try {
                const response = await fetch(url, { headers: { "Accept": "application/json" } });
                if (response.status === 401) { window.location.assign("/login?expired=1"); return; }
                if (!response.ok) throw new Error("Chart request failed");
                render(normalizeSeries(await response.json()));
                card.dataset.period = period;
                range?.querySelectorAll("[data-period]").forEach(button => { const active = button.dataset.period === period; button.classList.toggle("active", active); button.setAttribute("aria-pressed", String(active)); });
            } catch { error?.classList.remove("d-none"); }
            finally { loading?.classList.add("d-none"); if (chartWrap) chartWrap.classList.remove("opacity-25"); }
        };
        range?.querySelectorAll("[data-period]").forEach(button => button.addEventListener("click", () => load(button.dataset.period)));
        error?.querySelector("[data-retry]")?.addEventListener("click", () => load(card.dataset.period || "month"));
        if (endpoint && !chart) load(card.dataset.period || "month");
    });

    document.querySelectorAll("form:not([data-no-submit-lock])").forEach(form => form.addEventListener("submit", event => {
        const validator = window.jQuery && window.jQuery(form).data("validator");
        if (validator && !window.jQuery(form).valid()) return;
        if (!form.checkValidity()) return;
        if (form.matches("[data-confirm]") && form.dataset.confirmed !== "true") return;
        if (form.dataset.submitting === "true") { event.preventDefault(); return; }
        form.dataset.submitting = "true";
        form.querySelectorAll('button[type="submit"],[data-saving-button],input[type="submit"]').forEach(button => {
            button.disabled = true;
            if (button.tagName === "BUTTON") { button.dataset.originalText = button.textContent; button.innerHTML = '<span class="spinner-border spinner-border-sm me-2" aria-hidden="true"></span>Saving…'; }
        });
    }));

    document.querySelectorAll("[data-toast]").forEach(element => {
        if (!window.bootstrap) return;
        const toast = bootstrap.Toast.getOrCreateInstance(element, { autohide: element.dataset.autohide !== "false" });
        toast.show();
    });
    document.addEventListener("click", event => {
        const retry = event.target.closest("[data-retry]");
        if (retry && !retry.closest("[data-chart-error]")) window.location.reload();
    });
    window.MdmsUi = window.MdmsUi || {};
    window.MdmsUi.toast = (message, variant = "success", title = "Notification") => {
        const host = document.getElementById("toastHost") || (() => { const node = document.createElement("div"); node.id = "toastHost"; node.className = "toast-container position-fixed top-0 end-0 p-3"; document.body.append(node); return node; })();
        const toast = document.createElement("div"); toast.className = `toast align-items-center text-bg-${variant} border-0`; toast.setAttribute("role", "status");
        const wrapper = document.createElement("div"); wrapper.className = "d-flex";
        const body = document.createElement("div"); body.className = "toast-body"; body.textContent = `${title}: ${message}`;
        const close = document.createElement("button"); close.type = "button"; close.className = "btn-close btn-close-white me-2 m-auto"; close.dataset.bsDismiss = "toast"; close.setAttribute("aria-label", "Close");
        wrapper.append(body, close); toast.append(wrapper); host.append(toast); bootstrap.Toast.getOrCreateInstance(toast).show(); toast.addEventListener("hidden.bs.toast", () => toast.remove());
    };
})();
