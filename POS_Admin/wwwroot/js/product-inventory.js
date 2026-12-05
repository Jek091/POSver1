
const tabs = document.querySelectorAll(".tab");
const sections = document.querySelectorAll(".tab-content");

// Switch between tabs
function showTab(tabName) {
    tabs.forEach(tab => {
        tab.classList.toggle(
            "active",
            tab.dataset.tab === tabName
        );
    });

    sections.forEach(section => {
        section.classList.toggle(
            "active",
            section.id === tabName
        );
    });
}

// Tab click events
tabs.forEach(tab => {
    tab.addEventListener("click", () => {
        const tabName = tab.dataset.tab;

        if (!tabName) return;

        showTab(tabName);

        history.replaceState(
            null,
            "",
            "?tab=" + tabName
        );
    });
});

// Load the selected tab
const initialTab = document.body.dataset.activeTab || "products";
showTab(initialTab);

// Search functionality
function setupSearch(inputId, tableId) {
    const input = document.getElementById(inputId);
    const table = document.getElementById(tableId);

    if (!input || !table) return;

    input.addEventListener("input", () => {
        const search = input.value.toLowerCase();

        table.querySelectorAll("tbody tr").forEach(row => {
            row.style.display =
                row.innerText.toLowerCase().includes(search)
                    ? ""
                    : "none";
        });
    });
}

setupSearch("productSearch", "productsTable");
setupSearch("inventorySearch", "inventoryTable");

// Automatic refresh
let hasUnsavedChanges = false;

document.querySelectorAll("form").forEach(form => {
    form.addEventListener("input", () => {
        hasUnsavedChanges = true;
    });

    form.addEventListener("change", () => {
        hasUnsavedChanges = true;
    });
});

setInterval(() => {
    const isEditing =
        document.querySelector(
            "input:focus, textarea:focus, select:focus"
        ) !== null;

    const isDetailsOpen =
        document.querySelector("details[open]") !== null;

    if (
        document.visibilityState === "visible" &&
        !hasUnsavedChanges &&
        !isEditing &&
        !isDetailsOpen
    ) {
        window.location.reload();
    }
}, 15000);
