var breakup;
var save_status = true;
function formatCurrency(value) {
    return new Intl.NumberFormat('en-US', {
        style: 'currency',
        currency: 'INR' // Change to your desired currency code (e.g., 'USD')
    }).format(value);
};

function renderBreakup(employeeDetails, earningsData, deductionsData, employerDeductionsData, ctcCalculationsData) {
    employeeDetails = employeeDetails || {};
    earningsData = Array.isArray(earningsData) ? earningsData : [];
    deductionsData = Array.isArray(deductionsData) ? deductionsData : [];
    employerDeductionsData = Array.isArray(employerDeductionsData) ? employerDeductionsData : [];
    ctcCalculationsData = Array.isArray(ctcCalculationsData) ? ctcCalculationsData : [];
    // 1. Populate Employee Details
    $("#emp-code-display").text(employeeDetails.empCode || "N/A");
    $("#emp-name-display").text(employeeDetails.empName || "N/A");
    $("#emp-department-display").text(employeeDetails.dept || "N/A");
    $("#emp-designation-display").text(employeeDetails.desg || "N/A");
    $("#emp-company-display").text(employeeDetails.companyName || "N/A");
    $("#emp-location-display").text(employeeDetails.locationName || "N/A");

    const tbody = $("#breakup-table-body");
    const tfoot = $("#breakup-table-footer");
    tbody.empty();
    tfoot.empty();
    let gross = 0;
    let netEarnings = 0;

    // 2. Render Earnings Section
    tbody.append('<tr class="table-success"><th colspan="3">Earnings</th></tr>');
    earningsData.forEach(item => {
        if (item.isVisible == false) {
            return;
        }
        const monthly = item.amount;
        const annual = monthly * 12;
        tbody.append(`
						<tr>
							<td>${item.payrollHeadName}</td>
							<td class="text-end">${formatCurrency(monthly)}</td>
							<td class="text-end">${formatCurrency(annual)}</td>
						</tr>
					`);
    });
    tbody.append('<tr class="table-danger"><th colspan="3">Deductions</th></tr>');
    deductionsData.forEach(item => {
        if (item.isVisible == false) {
            return;
        }
        const monthly = item.amount;
        const annual = monthly * 12;
        tbody.append(`
						<tr>
							<td>${item.payrollHeadName}</td>
							<td class="text-end">${formatCurrency(monthly)}</td>
							<td class="text-end">${formatCurrency(annual)}</td>
						</tr>
					`);
    });
    tbody.append('<tr class="table-secondary"><th colspan="3">Employer Statutory Contributions</th></tr>');
    employerDeductionsData.forEach(item => {
        if (item.isVisible == false) {
            return;
        }
        const monthly = item.amount;
        const annual = monthly * 12;
        tbody.append(`
						<tr>
							<td>${item.payrollHeadName}</td>
							<td class="text-end">${formatCurrency(monthly)}</td>
							<td class="text-end">${formatCurrency(annual)}</td>
						</tr>
					`);
    });
    tbody.append('<tr class="table-info"><th colspan="3">CTC Calculations</th></tr>');
    ctcCalculationsData.forEach(item => {
        if (item.isVisible == false) {
            return;
        }
        if (item.name == "Gross") {
            gross = item.amount;
        }
        if (item.name == "NetEarnings") {
            netEarnings = item.amount;
        }
        const monthly = item.amount;
        const annual = monthly * 12;
        tbody.append(`
						<tr>
							<td>${item.payrollHeadName}</td>
							<td class="text-end">${formatCurrency(monthly)}</td>
							<td class="text-end">${formatCurrency(annual)}</td>
						</tr>
					`);
    });
    if (gross != netEarnings) {
        save_status = false;
    }
}
$(document).ready(function () {
    if (employeeBreakup != null) {
        renderBreakup(employeeBreakup.value.employeeDetails, employeeBreakup.value.breakup.earning, employeeBreakup.value.breakup.deduction, employeeBreakup.value.breakup.employer_Statutory_Contributions, employeeBreakup.value.breakup.ctC_Calculation);
        $(".breakup-results-area").removeClass("d-none").addClass("animate__animated animate__fadeIn");
    }
    $("#employeeId").select2({
        placeholder: "Search and Select Employee",
        allowClear: true,
        theme: "bootstrap-5",
        height: "resolve",
    });

    // Handle Form Submission
    $("#breakup-form").on("submit", function (e) {
        e.preventDefault();

        const employeeId = $("#employeeId").val();
        const grossValue = $("#grossValue").val();

        if (!employeeId || !grossValue) {
            alert("Please select an employee and enter the gross value.");
            return;
        }

        // Show Loading State
        const btn = $("#generate-btn");
        $("#loader").removeClass("d-none");
        btn.html('<span class="spinner-border spinner-border-sm me-2" role="status" aria-hidden="true"></span>Generating...');
        btn.prop("disabled", true);

        // AJAX call to your API endpoint
        $.ajax({
            url: '/PayrollBreakup/GenerateBreakup', // Replace with your actual API endpoint
            type: 'GET',
            data: { employeeId: employeeId, grossValue: grossValue },
            dataType: 'json',
            success: function (response) {
                // Response =  { employeeDetails: {...}, breakup: {...} }
                breakup = response;
                save_status = true;
                renderBreakup(response.employeeDetails, response.breakup.Earning, response.breakup.Deduction, response.breakup.Employer_Statutory_Contributions, response.breakup.CTC_Calculation);
                if (!save_status) {
                    Swal.fire({
                        icon: "error",
                        title: "Fromula Error",
                        text: "Gross and Net Earnings doesn't match, please check the formulas before processing the payroll.",
                    });
                }
                $(".breakup-results-area").removeClass("d-none").addClass("animate__animated animate__fadeIn");
            },
            error: function (xhr, status, error) {
                Swal.fire({
                    icon: "error",
                    title: "Fromula Error",
                    text: error
                    //footer: '<a href="#">Why do I have this issue?</a>'
                });
                console.error("API Error:", error);
            },
            complete: function () {
                // Reset Button State
                btn.html('<i class="bi bi-calculator me-2"></i>Generate Breakup');
                btn.prop("disabled", false);
                $("#loader").addClass("d-none");
            }
        });
    });

    $("#save-btn").on("click", function () {
        if (save_status == false) {
            Swal.fire({
                icon: "error",
                title: "Fromula Error",
                text: "Gross and Net Earnings doesn't match, please check the formulas before processing the payroll.",
            });
            return;
        } else {
            Swal.fire({
                title: "Are you sure?",
                text: "You won't be able to revert this!",
                icon: "warning",
                showCancelButton: true,
                confirmButtonColor: "#3085d6",
                cancelButtonColor: "#d33",
                confirmButtonText: "Yes, save the changes!"
            }).then((result) => {
                if (result.isConfirmed) {
                    $.ajax({
                        url: '/PayrollBreakup/Save',
                        type: 'Post',
                        data: JSON.stringify(
                            Object.values(breakup.breakup).flat()
                        ),
                        contentType: 'application/json',
                        success: function (response) {
                            Swal.fire({
                                icon: "success",
                                title: "Salary Breakup has been saved",
                                showConfirmButton: false,
                                timer: 1500
                            }).then(() => {
                                window.location = '/PayrollBreakup/Index';
                            });
                        },
                        error: function (xhr, status, error) {
                            console.error("API Error:", error);
                        }
                    });
                }
            });
        }
    });

    $("#edit-btn").on("click", function () {
        Swal.fire("Under Developement, Edit or Increment function will be live soon!!");
    });
});
$("#companyId").on("change", function () {
    $.ajax({
        url: '/api/Values/GetLocationSelectList',
        type: 'GET',
        data: { companyId: $(this).val() },
        success: function (data) {
            var locSelect = $('#locationId');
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
$("#locationId").on("change", function () {
    if ($(this).val() == null) return;
    $.ajax({
        url: '/api/values/GetCategorySelectList',
        type: 'GET',
        data: { locationId: $(this).val(), categoryType: "Salary" },
        success: function (data) {
            var locSelect = $('#categoryId');
            locSelect.empty();
            locSelect.append($('<option selected disabled value="">Select Category</option>'));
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
$("#categoryId").on("change", function () {
    if ($(this).val() == null) return;
    $.ajax({
        url: '/PayrollBreakup/GetEmployees',
        type: 'GET',
        data: { categoryId: $(this).val() },
        success: function (data) {
            var locSelect = $('#employeeId');
            locSelect.empty();
            locSelect.append($('<option selected disabled value="">Select Employee</option>'));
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