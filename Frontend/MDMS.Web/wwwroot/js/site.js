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
})();
