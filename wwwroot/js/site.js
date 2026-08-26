document.addEventListener("DOMContentLoaded", () => {
    document.querySelectorAll("[data-auto-dismiss]").forEach(message => {
        setTimeout(() => message.remove(), 5000);
    });

    document.querySelectorAll('[data-bs-toggle="tooltip"]')
        .forEach(element => new bootstrap.Tooltip(element));

    const form = document.getElementById("users-form");
    if (!form) {
        return;
    }

    const selectAll = document.getElementById("select-all");
    const rowCheckboxes = [...form.querySelectorAll(".user-selection")];
    const selectionButtons = [...document.querySelectorAll('[data-requires-selection][form="users-form"]')];

    const updateSelectionState = () => {
        const selectedCount = rowCheckboxes.filter(checkbox => checkbox.checked).length;

        selectionButtons.forEach(button => {
            button.disabled = selectedCount === 0;
        });

        selectAll.checked = rowCheckboxes.length > 0 && selectedCount === rowCheckboxes.length;
        selectAll.indeterminate = selectedCount > 0 && selectedCount < rowCheckboxes.length;
    };

    selectAll.disabled = rowCheckboxes.length === 0;
    selectAll.addEventListener("change", () => {
        rowCheckboxes.forEach(checkbox => {
            checkbox.checked = selectAll.checked;
        });
        updateSelectionState();
    });

    rowCheckboxes.forEach(checkbox => {
        checkbox.addEventListener("change", updateSelectionState);
    });

    updateSelectionState();
});
