let setIndex = document.querySelectorAll(".set-row").length;
let formulaEditors = {};
let formulaTimers = {};


//#region Condition Set Management
document.getElementById("add-set-btn").addEventListener("click", function() {
    addSet();
});
function addSet() {
    fetch('/PayrollConfigurations/AddSetPartial?index=' + setIndex)
        .then(res => res.text())
        .then(html => {
            document.getElementById("sets-container").insertAdjacentHTML("beforeend", html);
            const newTextarea = document.querySelector(`.set-row[data-index="${setIndex}"] .formula-textarea`);
            setIndex++;
        });
}
function removeSet(index) {
    let row = document.querySelector(`.set-row[data-index="${index}"]`);
    if (!row) return;

    row.style.transition = "opacity .25s";
    row.style.opacity = 0;

    setTimeout(() => row.remove(), 300);
}
document.addEventListener("click", function(e) {

    if (e.target.classList.contains("add-condition-btn")) {
        const setCard = e.target.closest(".set-row");
        const index = setCard.getAttribute("data-index");
        const container = setCard.querySelector(".conditions-container");
        const conditionCount = container.querySelectorAll(".condition-row").length;
        addCondition(index, conditionCount, container);
    }
});

//#endregion

//#region Condition Management
function addCondition(index, conditionCount, container) {
    fetch(`/PayrollConfigurations/AddConditionPartial?setIndex=${index}&conditionIndex=${conditionCount}`)
        .then(res => res.text())
        .then(html => {
            container.insertAdjacentHTML("beforeend", html);
        });
}
function removeCondition(btn) {
    btn.closest(".condition-row").remove();
}
//#endregion


//#region Result Type Management
function updateResultTypeUI(container) {
    let type = container.querySelector(".result-type").value;

    let fixedArea = container.querySelector(".fixed-area");
    let formulaArea = container.querySelector(".formula-area");
    let textarea = formulaArea.querySelector(".formula-textarea");
    let setIndex = textarea.dataset.setindex;

    if (type === "Fixed") {
        fixedArea.style.display = "";
        formulaArea.style.display = "none";
    } else {
        fixedArea.style.display = "none";
        formulaArea.style.display = "";
        if (!formulaEditors[setIndex]) {
            initCodeMirror(textarea);
        } else {
            setTimeout(() => {
                formulaEditors[setIndex].refresh();
            }, 50);
        }
    }
}
//#endregion

//On Load Management (Load data on edit)
document.addEventListener("DOMContentLoaded", function() {


    // Handle ALL existing sets (important for Edit mode)
    document.querySelectorAll(".set-row").forEach(row => {
        updateResultTypeUI(row);
    });

    document.querySelectorAll(".condition-scope").forEach(row => {
        populateFieldSelect(row, false)
    });

    // Handle changes dynamically
    document.addEventListener("change", function(e) {
        if (e.target.classList.contains("result-type")) {
            let row = e.target.closest(".set-row");
            updateResultTypeUI(row);
        }
        if (e.target.classList.contains("condition-scope")) {
            populateFieldSelect(e.target, true);
        }
    });
});

//Condition Field Population (Change on scope)
function populateFieldSelect(scopeSelect, changeStatus) {
    const row = scopeSelect.closest(".condition-row");
    const fieldSelect = row.querySelector(".condition-field");
    let currentValue = fieldSelect.dataset.current;
    if (changeStatus) {
        currentValue = '';
        fieldSelect.value = '';
    }
    // clear existing
    fieldSelect.innerHTML = '<option selected disabled value="">--Select--</option>';

    let list = [];

    if (scopeSelect.value === "Payroll") {
        list = payrollFields;
    } else if (scopeSelect.value === "Employee") {
        list = employeeFields;
    }

    list.forEach(item => {
        fieldSelect.innerHTML += `<option value="${item}">${item}</option>`;
    });
    if (currentValue) {
        fieldSelect.value = currentValue;
    }
}

//Employee fields with == or != options
const employeeRestrictedFields = [
    "EmployeeCode",
    "Gender",
    "SalaryCategory",
    "Department",
    "Designation",
    "EmploymentType",
    "Grade",
    "ESICNumber",
    "UANNumber",
    "PFNumber",
    "Nationality"
];
const employeeDropdownFields = [
    "EmployeeCode",
    "Gender",
    "SalaryCategory",
    "Department",
    "Designation",
    "EmploymentType",
    "Grade",
    "Nationality"
];
const dropdownSources = {
    EmployeeCode: employeeCode,
    Gender: gender,
    SalaryCategory: categories,
    Department: department,
    Designation: designation,
    EmploymentType: employmentType,
    Grade: grade,
    Nationality: nationality
};

//restrict options to == or !=
function restrictConditionType($conditionType, restrict) {
    // Cache original options once
    if (!$conditionType.data('all-options')) {
        $conditionType.data('all-options', $conditionType.html());
    }

    if (restrict) {
        $conditionType.html(`
            <option value="==">=</option>
            <option value="!=">!=</option>
        `);
    } else {
        $conditionType.html($conditionType.data('all-options'));
    }

    $conditionType.val('');
}

// Handle scope & field change
$(document).on('change', '.condition-scope, .condition-field', function () {
    const $row = $(this).closest('.condition-row');
    initializeConditionRow($row);
});


function buildDropdown(name, items, selectedValue) {
    let html = `<select class="form-select form-select-sm cond-from select2" name="${name}">`;
    html += `<option value="">--Select--</option>`;

    items.forEach(x => {
        const selected = x == selectedValue ? 'selected' : '';
        html += `<option value="${x}" ${selected}>${x}</option>`;
    });

    html += `</select>`;
    return html;
}

$(document).on("change", ".condition-type", function() {
    var t = $(this).val();
    var $to = $(this).closest('.condition-row').find('.cond-to');
    if (t === 'Between') $to.show(); else $to.hide();
});
//init
$(document).ready(function () {

    $('.condition-row').each(function () {
        initializeConditionRow($(this));
    });

});
function initializeConditionRow($row) {

    // Capture values FIRST before modifying anything
    const scope = $row.find('.condition-scope').val();
    const field = $row.find('.condition-field').val();
    const conditionTypeValue = $row.find('.condition-type').val();
    const fromValue = $row.find('.cond-from').val();
    const inputName = $row.find('.cond-from').attr('name');

    const $conditionType = $row.find('.condition-type');
    const $fromCell = $row.find('.cond-from').closest('td');

    let isRestrictedField = scope === "Employee" && employeeRestrictedFields.includes(field);
    let isDropdownField = scope === "Employee" && employeeDropdownFields.includes(field);

    /* ---------------- ConditionType ---------------- */

    restrictConditionType($conditionType, isRestrictedField);

    // Re-apply selected condition type
    if (conditionTypeValue) {
        $conditionType.val(conditionTypeValue);
    }

    /* ---------------- FromValue ---------------- */

    if (isDropdownField) {

        let dropdownHtml = buildDropdown(inputName, dropdownSources[field], fromValue);

        $fromCell.html(dropdownHtml);

        const $select = $fromCell.find('select');

        // Initialize Select2 HERE
        $select.select2({
            width: '100%',
            theme: "bootstrap-5",
            placeholder: '--Select--',
            allowClear: true
        });
        return;
    }

    // Default textbox
    $fromCell.html(`
        <input class="form-control form-control-sm cond-from only-decimals"
               type="number"
               name="${inputName}"
               value="${fromValue ?? ''}" />
    `);
}

//#region Code Mirror Initialization and Formula Validation
function initCodeMirror(textarea) {

    const setIndex = textarea.dataset.setindex;

    const editor = CodeMirror.fromTextArea(textarea, {
        lineNumbers: false,
        mode: "javascript",
        theme: "default",
        tabSize: 2
    });
    formulaEditors[setIndex] = editor;

    // handle change
    editor.on("change", () => {
        debounceFormulaValidation(setIndex, editor.getValue());
    });
}
function debounceFormulaValidation(setIndex, formulaText, delay = 600) {

    // If a timer already exists → clear it
    if (formulaTimers[setIndex]) {
        clearTimeout(formulaTimers[setIndex]);
    }

    // Create a new timer
    formulaTimers[setIndex] = setTimeout(() => {
        validateFormula(setIndex, formulaText);
    }, delay);
}
function validateFormula(setIndex, formulaText) {

    const feedback = document.querySelector(
        `.set-row[data-index="${setIndex}"] .formula-feedback`
    );

    fetch('/PayrollConfigurations/ValidateFormula', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'RequestVerificationToken': document
                .querySelector('input[name="__RequestVerificationToken"]').value
        },
        body: JSON.stringify({ formula: formulaText, formulaHeadName: head.FormulaHeadName, companyId: head.CompanyId, locationId: head.LocationId })
    })
        .then(r => r.json())
        .then(res => {
            if (res.isValid) {
                feedback.textContent = "";
            } else {
                feedback.textContent = res.errorMessage;
            }
        })
        .catch(() => feedback.textContent = "Validation failed.");
}
document.addEventListener("shown.bs.collapse", function(e) {

    // Get index from collapse_x
    const index = e.target.id.replace("collapse_", "");

    const textarea = document.querySelector(
        `.set-row[data-index="${index}"] .formula-textarea`
    );

    if (!textarea) return;

    // If editor exists → refresh, otherwise initialize
    if (formulaEditors[index]) {
        formulaEditors[index].refresh();
    } else {
        initCodeMirror(textarea);
    }
});
//#endregion


