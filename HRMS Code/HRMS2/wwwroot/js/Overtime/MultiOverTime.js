let employeeDataTable;
let futureEmployeeDataTable
function updateHeaderState() {

    let totalRows = $(".hourOption[data-type='2']:enabled").length;

    let checked2 = $(".hourOption[data-type='2']:enabled:checked").length;
    let checked4 = $(".hourOption[data-type='4']:enabled:checked").length;

    $("#selectAll2Hours")
        .prop("checked", checked2 === totalRows && totalRows > 0)
        .prop("indeterminate", checked2 > 0 && checked2 < totalRows);

    $("#selectAll4Hours")
        .prop("checked", checked4 === totalRows && totalRows > 0)
        .prop("indeterminate", checked4 > 0 && checked4 < totalRows);
}
function toggleRowInputs(empId, enabled) {

    let isLocked = $(`.rowSelect[data-empid='${empId}']`).data("locked");

    if (!enabled) {
        // Disable everything
        $(`.hourOption[data-empid='${empId}']`).prop("disabled", true);
        $(`.customHour[data-empid='${empId}']`).prop("disabled", true);
    } else {
        if (isLocked) {
            // 🔒 LOCKED → always readonly
            $(`.hourOption[data-empid='${empId}']`).prop("disabled", true);
            $(`.customHour[data-empid='${empId}']`).prop("disabled", true);
        } else {
            // ✅ NORMAL → editable
            $(`.hourOption[data-empid='${empId}']`).prop("disabled", false);
            $(`.customHour[data-empid='${empId}']`).prop("disabled", false);
        }
    }
}
function syncInitialState() {
    $(".rowSelect").each(function () {
        let empId = $(this).data("empid");
        let isSelected = $(this).is(":checked");

        toggleRowInputs(empId, isSelected);
    });
}

$("#selectAll2Hours").change(function () {

    let isChecked = $(this).prop("checked");

    $("#selectAll4Hours").prop("checked", false);

    $(".rowSelect").each(function () {

        let empId = $(this).data("empid");
        let isLocked = $(this).data("locked");

        if (isLocked) return;

        if (isChecked) {
            // ✅ SELECT + APPLY
            $(this).prop("checked", true);
            toggleRowInputs(empId, true);

            $(`.hourOption[data-empid='${empId}'][data-type='4']`).prop("checked", false);
            $(`.customHour[data-empid='${empId}']`).val("");
            $(`.hourOption[data-empid='${empId}'][data-type='2']`).prop("checked", true);
        }
        else {
            // 🔥 UNCHECK → CLEAR VALUES + UNSELECT ROW
            $(this).prop("checked", false);
            toggleRowInputs(empId, false);

            $(`.hourOption[data-empid='${empId}']`).prop("checked", false);
            $(`.customHour[data-empid='${empId}']`).val("");
        }
    });

    updateHeaderState();
});
$("#selectAll4Hours").change(function () {

    let isChecked = $(this).prop("checked");

    $("#selectAll2Hours").prop("checked", false);

    $(".rowSelect").each(function () {

        let empId = $(this).data("empid");
        let isLocked = $(this).data("locked");

        if (isLocked) return;

        if (isChecked) {
            $(this).prop("checked", true);
            toggleRowInputs(empId, true);

            $(`.hourOption[data-empid='${empId}'][data-type='2']`).prop("checked", false);
            $(`.customHour[data-empid='${empId}']`).val("");
            $(`.hourOption[data-empid='${empId}'][data-type='4']`).prop("checked", true);
        }
        else {
            // 🔥 CLEAR
            $(this).prop("checked", false);
            toggleRowInputs(empId, false);

            $(`.hourOption[data-empid='${empId}']`).prop("checked", false);
            $(`.customHour[data-empid='${empId}']`).val("");
        }
    });

    updateHeaderState();
});
$("#selectAllRows").change(function () {
    let isChecked = $(this).is(":checked");

    $(".rowSelect").each(function () {

        let empId = $(this).data("empid");

        $(this).prop("checked", isChecked);
        toggleRowInputs(empId, isChecked);
    });
});

$(document).on("change", ".hourOption", function () {
    let empId = $(this).data("empid");

    if ($(this).is(":checked")) {
        $(`.rowSelect[data-empid='${empId}']`).prop("checked", true);
        toggleRowInputs(empId, true);
    }

    // Uncheck other option
    $(`.hourOption[data-empid='${empId}']`).not(this).prop("checked", false);

    updateHeaderState();
});

$(document).on("input", ".customHour", function () {

    let empId = $(this).data("empid");
    let value = $(this).val();

    if (value) {

        // ✅ select row
        $(`.rowSelect[data-empid='${empId}']`).prop("checked", true);
        toggleRowInputs(empId, true);

        // 🔥 IMPORTANT: uncheck 2hr / 4hr
        $(`.hourOption[data-empid='${empId}']`).prop("checked", false);
    }

    updateHeaderState();
});

$(document).on("change", ".rowSelect", function () {
    let empId = $(this).data("empid");
    let isSelected = $(this).is(":checked");

    toggleRowInputs(empId, isSelected);
});

function loadFutureEmployees(departmentId, shiftId, overTimeDate) {

    $.ajax({
        url: "/OverTime/GetPostEmployeesApi",
        type: "GET",
        data: { departmentId, shiftId, overTimeDate },
        success: function (res) {

            futureEmployeeDataTable.clear();

            if (res && res.length > 0) {
                res.forEach(function (emp) {

                    let isLocked = emp.actualWorkedHours != null;

                    let twoChecked = "";
                    let fourChecked = "";
                    let customValue = "";
                    let readOnlyAttr = "";

                    let hours = 0;

                    if (isLocked) {
                        readOnlyAttr = "readonly";

                        // ✅ Parse TimeOnly string "HH:mm:ss"
                        let timeParts = emp.actualWorkedHours.split(':');
                        let hh = parseInt(timeParts[0]);
                        let mm = parseInt(timeParts[1]);

                        hours = hh + (mm / 60);

                        if (hours === 2) {
                            twoChecked = "checked";
                        }
                        else if (hours === 4) {
                            fourChecked = "checked";
                        }
                        else {
                            customValue = hours;
                        }
                    }
                    let isChecked = isLocked ? "checked" : "";

                    let selectCheckbox = `
                        <input type="checkbox"
                               class="rowSelect form-check-input"
                               data-empid="${emp.employeeId}"
                               data-locked="${isLocked}"
                               ${isChecked} />
                    `;

                    let twoHour = `
                        <input type="checkbox"
                               class="hourOption form-check-input"
                               data-type="2"
                               data-empid="${emp.employeeId}"
                               ${twoChecked} />
                    `;

                    let fourHour = `
                        <input type="checkbox"
                               class="hourOption form-check-input"
                               data-type="4"
                               data-empid="${emp.employeeId}"
                               ${fourChecked} />
                    `;

                    let customHour = `
                        <input type="number"
                               min="1" max="12"
                               step="0.5"
                               class="form-control customHour"
                               data-empid="${emp.employeeId}"
                               value="${customValue}"
                               placeholder="Hours"
                               style="width:80px;"
                               ${readOnlyAttr} />
                    `;

                    futureEmployeeDataTable.row.add([
                        selectCheckbox,
                        emp.employeeCode,
                        emp.employeeName,
                        twoHour,
                        fourHour,
                        customHour
                    ]);
                });
            }

            futureEmployeeDataTable.draw();
            syncInitialState();
        },
        error: function () {
            alert("Error loading employees.");
        }
    });
}
$(document).ready(function () {
    $(".futureDateInput").flatpickr({
        dateFormat: "Y-m-d",
        static: true,
        allowInput: true,
        altInput: true,
        altFormat: "F j, Y"
    });
    futureEmployeeDataTable = $("#futureEmployeeTable").DataTable({
        paging: false,
        searching: true,
        ordering: false,
        info: false,
        scrollY: "500px",
        scrollCollapse: true
    });
    function checkAndLoad() {
        var otDate = $("#OverTimeDate").val();
        var departmentId = $("#DepartmentId").val();
        var shiftId = $("#ShiftId").val();

        if (!otDate || !departmentId || !shiftId) return;

        loadFutureEmployees(departmentId, shiftId, otDate);
    }

    $("#DepartmentId, #ShiftId, #OverTimeDate").on("change", checkAndLoad);

    checkAndLoad();
});

$("#submitBtn").click(function () {

    let purpose = $("#bulkPurpose").val();

    // 🔥 PURPOSE VALIDATION
    if (!purpose || purpose.trim() === "") {
        Swal.fire({
            icon: "warning",
            title: "Purpose Required",
            text: "Please enter purpose for overtime.",
            confirmButtonText: "OK"
        });

        // Optional UX: focus textarea
        $("#bulkPurpose").focus();

        return;
    }

    let employees = [];
    let invalidRows = [];

    // 🔥 Reset previous highlights
    $("#futureEmployeeTable tbody tr").removeClass("invalid-row");

    $("#futureEmployeeTable tbody tr").each(function () {

        let $row = $(this);
        let $rowSelect = $row.find(".rowSelect");

        let isSelected = $rowSelect.is(":checked");
        if (!isSelected) return;

        let empId = $rowSelect.data("empid");

        let two = $row.find(".hourOption[data-type='2']").is(":checked");
        let four = $row.find(".hourOption[data-type='4']").is(":checked");
        let custom = $row.find(".customHour").val();

        let hours = 0;

        if (two) hours = 2;
        else if (four) hours = 4;
        else if (custom) hours = parseFloat(custom);

        if (!hours || hours <= 0) {
            invalidRows.push($row);
            return;
        }

        employees.push({
            employeeId: empId,
            overTimeHours: hours
        });

    });

    // ❌ Highlight invalid rows
    if (invalidRows.length > 0) {

        invalidRows.forEach(row => row.addClass("invalid-row"));

        Swal.fire({
            icon: "warning",
            title: "Missing Hours",
            text: "Some selected employees don't have overtime hours."
        });

        return;
    }

    if (employees.length === 0) {
        Swal.fire({
            icon: "warning",
            title: "No Selection",
            text: "Please select at least one employee with valid overtime hours."
        });
        return;
    }

    let request = {
        departmentId: $("#DepartmentId").val(),
        shiftId: $("#ShiftId").val(),
        overTimeDate: $("#OverTimeDate").val(),
        purpose: purpose.trim(), // ✅ clean value
        employees: employees
    };

    $.ajax({
        url: "/OverTime/MultiOT",
        type: "POST",
        contentType: "application/json",
        data: JSON.stringify(request),
        success: function () {

            Swal.fire({
                icon: "success",
                title: "Success",
                text: "Overtime submitted successfully!",
                timer: 2000,
                showConfirmButton: false
            });

            setTimeout(() => {
                window.location.href = "/OverTime/Index";
            }, 2000);
        },
        error: function () {
            Swal.fire({
                icon: "error",
                title: "Error",
                text: "Something went wrong while submitting overtime."
            });
        }
    });

});