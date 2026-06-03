let payDaysLoaded = false;
let salaryLoaded = false;

function format(val) {
    return (val ?? 0).toFixed(2);
}
function getPayDays() {

    let formData = {
        CompanyId: $("#CompanyId").val(),
        LocationId: $("#LocationId").val(),
        EmployeeCategory: $("#EmployeeCategory").val(),
        Month: $("#Month").val(),
        Year: $("#Year").val()
    };

    if (!formData.CompanyId || !formData.LocationId) {
        alert("Please select Company and Location");
        return;
    }

    $.ajax({
        url: "/Payroll/CalculatePayDays",
        type: "POST",
        data: formData,
        success: function (res) {

            let table = $("#PayDaysTable");

            // Destroy DataTable if already initialized
            if ($.fn.DataTable.isDataTable(table)) {
                table.DataTable().clear().destroy();
            }

            let tbody = table.find("tbody");
            tbody.empty();

            if (res && res.length > 0) {


                res.forEach(emp => {

                    let row = `
                        <tr>
                            <td>${emp.employeeCode}</td>
                            <td>${emp.employeeName}</td>
                            <td>${emp.designation}</td>

                            <td>${format(emp.presentDays)}</td>
                            <td>${format(emp.absentDays)}</td>
                            <td>${format(emp.holidays)}</td>
                            <td>${format(emp.weekOffs)}</td>
                            <td>${format(emp.leaveDays)}</td>
                            <td>${format(emp.odDays)}</td>

                            <td>${emp.penaltyDaysCount}</td>
                            <td>${format(emp.lateComingPenalty)}</td>
                            <td>${format(emp.totalPenalty)}</td>
                            <td><b>${format(emp.totalPayDays)}</b></td>

                            <td class="${emp.sandwichPolicyApplied ? "text-danger" : "text-success"}">
                                ${emp.sandwichPolicyApplied ? "Applied" : "Not Applied"}
                            </td>
                        </tr>
                    `;

                    tbody.append(row);
                });
            }

            // Reinitialize DataTable
            table.DataTable({
                paging: true,
                searching: true,
                ordering: true,
                destroy: true
            });

            $("#PayDaysBlock").show();
            payDaysLoaded = true;
        },
        error: function (err) {
            console.error(err);
            alert("Error fetching data");
        }
    });
}


function getSalary() {
    if (!payDaysLoaded) {
        alert("Please calculate Pay Days first");
        return;
    }

    let formData = {
        CompanyId: $("#CompanyId").val(),
        LocationId: $("#LocationId").val(),
        EmployeeCategory: $("#EmployeeCategory").val(),
        Month: $("#Month").val(),
        Year: $("#Year").val()
    };

    if (!formData.CompanyId || !formData.LocationId) {
        alert("Please select Company and Location");
        return;
    }

    $.ajax({
        url: "/Payroll/CalculateSalary",
        type: "POST",
        data: formData,
        success: function (res) {

            let table = $("#SalaryTable");

            if ($.fn.DataTable.isDataTable(table)) {
                table.DataTable().clear().destroy();
            }

            let thead = table.find("thead");
            let tbody = table.find("tbody");

            thead.empty();
            tbody.empty();

            if (!res || res.length === 0) return;

            // ✅ 1. Collect dynamic columns
            let earningHeads = new Set();
            let deductionHeads = new Set();

            res.forEach(emp => {
                Object.keys(emp.earnings || {}).forEach(k => earningHeads.add(k));
                Object.keys(emp.deductions || {}).forEach(k => deductionHeads.add(k));
            });

            earningHeads = Array.from(earningHeads);
            deductionHeads = Array.from(deductionHeads);

            // ✅ 2. Build header
            let headerRow = `<tr>
                <th>Employee Code</th>
                <th>Employee Name</th>`;

            earningHeads.forEach(h => {
                headerRow += `<th>${h}</th>`;
            });

            headerRow += `<th>Total Earnings</th>`;

            deductionHeads.forEach(h => {
                headerRow += `<th>${h}</th>`;
            });

            headerRow += `
                <th>Total Deductions</th>
                <th>Net Pay</th>
            </tr>`;

            thead.append(headerRow);

            // ✅ 3. Build rows
            res.forEach(emp => {

                let row = `
                    <tr>
                        <td>${emp.employeeCode}</td>
                        <td>${emp.employeeName}</td>
                `;

                // Earnings
                earningHeads.forEach(h => {
                    row += `<td>${format(emp.earnings?.[h])}</td>`;
                });

                row += `<td><b>${format(emp.totalEarnings)}</b></td>`;

                // Deductions
                deductionHeads.forEach(h => {
                    row += `<td>${format(emp.deductions?.[h])}</td>`;
                });

                row += `
                    <td><b>${format(emp.totalDeductions)}</b></td>
                    <td class="fw-bold text-success">${format(emp.netPay)}</td>
                </tr>
                `;

                tbody.append(row);
            });

            // ✅ 4. Init DataTable
            table.DataTable({
                paging: true,
                searching: true,
                ordering: true,
                scrollX: true,
                destroy: true
            });

            $("#SalaryBlock").show();
            salaryLoaded = true;
        },
        error: function (err) {
            console.error(err);
            alert("Error fetching salary data");
        }
    });
}

function savePayroll() {

    if (!payDaysLoaded) {
        alert("Please calculate Pay Days first");
        return;
    }
    if (!salaryLoaded) {
        alert("Please calculate Salary first");
        return;
    }

    let formData = {
        CompanyId: $("#CompanyId").val(),
        LocationId: $("#LocationId").val(),
        EmployeeCategory: $("#EmployeeCategory").val(),
        Month: $("#Month").val(),
        Year: $("#Year").val()
    };

    if (!formData.CompanyId || !formData.LocationId) {
        alert("Please select Company and Location");
        return;
    }

    // 🔥 Confirmation before overwrite
    if (!confirm("This will overwrite existing payroll if already saved. Continue?")) {
        return;
    }

    // 🔥 Disable buttons to prevent double click
    $("button").prop("disabled", true);

    $.ajax({
        url: "/Payroll/SavePayroll",
        type: "POST",
        data: formData,
        success: function (res) {

            alert(res.message || "Payroll saved successfully");

            // Optional: reset state
            payDaysLoaded = false;

            // Optional: hide tables after save
            // $("#PayDaysBlock").hide();
            // $("#SalaryBlock").hide();
        },
        error: function (err) {
            console.error(err);

            let msg = err.responseText || "Error saving payroll";
            alert(msg);
        },
        complete: function () {
            $("button").prop("disabled", false);
        }
    });
}

$("#CompanyId").on("change", function () {
    $.ajax({
        url: '/api/Values/GetLocationSelectList',
        type: 'GET',
        data: { companyId: $(this).val() },
        success: function (data) {
            var locSelect = $('#LocationId');
            locSelect.empty();
            locSelect.append($('<option selected disabled value="">Select Location</option>'));
            $.each(data, function (index, value) {
                locSelect.append($('<option></option>').val(value.value).text(value.text));
            });
            locSelect.trigger('change');
        },
        error: function (xhr, status, error) {
            console.error("Error fetching locations: " + error);
        }
    });
});
$("#LocationId").on("change", function () {
    if ($(this).val() == null) return;
    $.ajax({
        url: '/api/Values/GetCategorySelectList',
        type: 'GET',
        data: { locationId: $(this).val(), categoryType: "Employee" },
        success: function (data) {
            var catSelect = $('#EmployeeCategory');
            catSelect.empty();
            catSelect.append($('<option selected value="">Select Category</option>'));
            $.each(data, function (index, value) {
                catSelect.append($('<option></option>').val(value.value).text(value.text));
            });
        },
        error: function (xhr, status, error) {
            console.error("Error fetching categories: " + error);
        }
    });
});
