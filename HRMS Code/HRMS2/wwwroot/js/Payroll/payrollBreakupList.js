function download(companyId, locationId, categoryId) {
    if (!companyId || !locationId || !categoryId) {
        Swal.fire("Error", "Please select Company, Location, and Category first", "error");
        return;
    }

    Swal.fire({
        title: "Downloading...",
        text: "Please wait while we prepare your file",
        allowOutsideClick: false,
        didOpen: () => {
            Swal.showLoading();
        }
    });
    let nativeXhr;
    $.ajax({
        url: `/PayrollBreakup/ExportData?companyId=${companyId}&locationId=${locationId}&categoryId=${categoryId}`,
        method: "GET",
        xhrFields: {
            responseType: 'blob'
        },
        xhr: function () {
            nativeXhr = $.ajaxSettings.xhr();
            return nativeXhr;
        },
        success: function (data, status, xhr) {

            Swal.close(); // ✅ close loader

            var fileName = "Salary_Data.xlsx";
            var disposition = xhr.getResponseHeader('Content-Disposition');

            if (disposition) {
                var utf8Match = disposition.match(/filename\*=UTF-8''([^;]+)/);
                if (utf8Match && utf8Match[1]) {
                    fileName = decodeURIComponent(utf8Match[1]);
                } else {
                    var match = disposition.match(/filename="?([^"]+)"?/);
                    if (match && match[1]) {
                        fileName = match[1];
                    }
                }
            }
            // Create blob and download
            var blob = new Blob([data], { type: xhr.getResponseHeader('Content-Type') });
            var link = document.createElement('a');
            link.href = window.URL.createObjectURL(blob);
            link.download = fileName;
            link.click();

            // ✅ Success alert
            Swal.fire("Success", "Salary data downloaded successfully", "success");
        },
        error: function (xhr) {
            Swal.close();
            let defaultMessage = "Something went wrong";

            // 3. Use nativeXhr.response instead of xhr.response
            let errorBlob = nativeXhr.response;

            if (errorBlob instanceof Blob) {
                const reader = new FileReader();
                reader.onload = function () {
                    try {
                        // Try to parse the JSON message from the backend
                        const errorObj = JSON.parse(this.result);
                        Swal.fire("Error", errorObj.message || defaultMessage, "error");
                    } catch (e) {
                        // If not JSON, show the raw text
                        Swal.fire("Error", this.result || defaultMessage, "error");
                    }
                };
                reader.readAsText(errorBlob);
            } else {
                // Fallback for network errors where there is no body
                Swal.fire("Error", xhr.statusText || defaultMessage, "error");
            }
        }
    });
}
function loadLocations(companyId) {
    $("#locationId").empty();
    $("#locationId").append('<option selected disabled value="">Select Location</option>');
    $.ajax({
        url: '/api/Values/GetLocationSelectList',
        type: 'GET',
        data: { companyId: companyId },
        dataType: 'json',
        success: function (data) {
            $.each(data, function (i, item) {
                $("#locationId").append('<option value="' + item.value + '">' + item.text + '</option>');
            });
        },
        error: function (xhr, status, error) {
            console.error('Error fetching locations:', error);
        }
    });
}

function loadCategories(locationId) {
    $("#categoryId").empty();
    $("#categoryId").append('<option selected disabled value="">Select Category</option>');
    $.ajax({
        url: '/api/values/GetCategorySelectList',
        type: 'GET',
        data: { locationId: locationId, categoryType: "Salary" },
        dataType: 'json',
        success: function (data) {
            $.each(data, function (i, item) {
                $("#categoryId").append('<option value="' + item.value + '">' + item.text + '</option>');
            });
        },
        error: function (xhr, status, error) {
            console.error('Error fetching locations:', error);
        }
    });
}

function savePayrollState() {
    const state = {
        companyId: $("#companyId").val(),
        locationId: $("#locationId").val(),
        categoryId: $("#categoryId").val(),
        tableData: $('#empTable').DataTable().rows().data().toArray()
    };

    sessionStorage.setItem("payrollBreakupState", JSON.stringify(state));
}

$(document).ready(function () {
    const urlParams = new URLSearchParams(window.location.search);
    const isReturning = urlParams.get("return") === "true";
    if (!isReturning) {
        sessionStorage.removeItem("payrollBreakupState");
        return;
    }
    const savedState = sessionStorage.getItem("payrollBreakupState");

    if (!savedState) return;

    const state = JSON.parse(savedState);
    // Restore company
    $("#companyId").val(state.companyId);

    // Load locations, then restore location
    loadLocations(state.companyId);

    setTimeout(() => {
        $("#locationId").val(state.locationId);
    }, 300);

    // Restore category
    loadCategories(state.locationId);

    setTimeout(() => {
        $("#categoryId").val(state.categoryId);
    }, 300);

    // Restore table
    $("#tableContainer").removeClass('d-none');

    const table = $('#empTable').DataTable();
    table.clear();

    state.tableData.forEach(row => {
        table.row.add(row);
    });

    table.draw(false);
    feather.replace();
});

$("#companyId").on("change", function () {
    var companyId = $(this).val();
    if (companyId) {
        loadLocations(companyId);
    }
});

$("#locationId").on("change", function () {
    var locationId = $(this).val();
    if (locationId) {
        loadCategories(locationId);
    }
});

let clickedButton = "";

$("#generate-btn").on("click", function () {
    clickedButton = "generate";
});

$("#export-btn").on("click", function () {
    clickedButton = "export";
});

$("#import-btn").on("click", function () {
    Swal.fire({
        title: "Salary Breakup Import",
        showCloseButton: true,
        showCancelButton: true,
        confirmButtonText: "Automatic Formula Based",
        cancelButtonText: "Manual Breakup",
        confirmButtonColor: "#3085d6",
        cancelButtonColor: "#d33",
    }).then((result) => {
        if (result.isConfirmed) window.location.href = "/PayrollBreakup/Import";
        else if (result.dismiss === Swal.DismissReason.cancel) window.location.href = "/PayrollBreakup/ManualImport";
    });
});


$("#categoryForm").on("submit", function (e) {
    e.preventDefault();

    var companyId = $("#companyId").val();
    var locationId = $("#locationId").val();
    var categoryId = $("#categoryId").val();

    if (clickedButton === "export") {
        return download(companyId, locationId, categoryId);
    }

    // Default = Load Data
    sessionStorage.removeItem("payrollBreakupState");

    $("#loader").removeClass("d-none");
    $("#tableContainer").addClass("d-none");

    $.ajax({
        url: '/PayrollBreakup/GetEmployeeBreakup',
        type: 'GET',
        data: {
            companyId: companyId,
            locationId: locationId,
            categoryId: categoryId
        },
        dataType: 'json',
        success: function (data) {
            var table = $('#empTable').DataTable();
            $("#tableContainer").removeClass('d-none');
            table.clear().draw();

            $.each(data, function (i, item) {
                table.row.add([
                    item.employeeCode,
                    item.employeeName,
                    item.amount,
                    `<a href="/PayrollBreakup/Details/${item.employeeId}" onclick="savePayrollState()"><i class="bi bi-pencil-square"></i></a>`
                ]).draw(false);
            });

            feather.replace();
            $("#loader").addClass("d-none");
        },
        error: function () {
            $("#loader").addClass("d-none");
        }
    });
});