(() => {
    const themeKey = "readhouse.theme";
    const toggle = document.querySelector("#theme-toggle");
    let darkMode = false;

    try {
        darkMode = localStorage.getItem(themeKey) === "dark";
    } catch (error) {
        console.warn("Uložené nastavení vzhledu nelze načíst; použije se světlý režim.", error);
    }

    const applyTheme = () => {
        document.body.classList.toggle("dark-mode", darkMode);
        if (toggle) {
            toggle.setAttribute("aria-pressed", String(darkMode));
            toggle.setAttribute("aria-label", darkMode ? "Vypnout tmavý režim" : "Zapnout tmavý režim");
            toggle.querySelector(".theme-toggle-icon").textContent = darkMode ? "☀" : "☾";
            toggle.querySelector(".theme-toggle-label").textContent = darkMode ? "Světlý režim" : "Tmavý režim";
        }
        document.dispatchEvent(new CustomEvent("readhouse:themechange", { detail: { darkMode } }));
    };

    applyTheme();

    toggle?.addEventListener("click", () => {
        darkMode = !darkMode;
        applyTheme();
        try {
            localStorage.setItem(themeKey, darkMode ? "dark" : "light");
        } catch (error) {
            console.error("Nastavení vzhledu se nepodařilo uložit.", error);
        }
    });
})();
