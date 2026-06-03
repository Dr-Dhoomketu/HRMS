//#region Files
const MAX_FILE_SIZE = 1 * 1024 * 1024; // 1MB

document.addEventListener("DOMContentLoaded", () => {
    showExistingFile(
        document.getElementById("GovernmentIdDocumentPath")?.value,
        "govPreview"
    );

    showExistingFile(
        document.getElementById("EmployeePhotoPath")?.value,
        "photoPreview"
    );
});

function showExistingFile(path, previewId) {
    if (!path) return;

    const preview = document.getElementById(previewId);

    // ✅ Make path absolute
    const fullPath = "/" + path;

    if (path.endsWith(".pdf")) {
        preview.innerHTML = `
            <embed src="${fullPath}" type="application/pdf" width="100%" height="250px" />
        `;
    } else {
        preview.innerHTML = `
            <img src="${fullPath}" class="img-thumbnail" style="max-height:250px;" />
        `;
    }
}

function previewFile(input, previewId, type) {
    const preview = document.getElementById(previewId);
    preview.innerHTML = "";

    if (!input.files || !input.files[0]) return;

    const file = input.files[0];

    let allowedTypes =
        type === "gov"
            ? ["image/jpeg", "image/png", "application/pdf"]
            : ["image/jpeg", "image/png"];

    if (!allowedTypes.includes(file.type)) {
        alert("Invalid file type selected.");
        input.value = "";
        return;
    }

    if (file.size > MAX_FILE_SIZE) {
        alert("File size must not exceed 1MB.");
        input.value = "";
        return;
    }

    const url = URL.createObjectURL(file);

    if (file.type.startsWith("image/")) {
        preview.innerHTML = `
					<img src="${url}" class="img-thumbnail" style="max-height:250px;" />
				`;
    } else {
        preview.innerHTML = `
					<embed src="${url}" type="application/pdf" width="100%" height="250px" />
				`;
    }
}


//#endregion

//#region Address
document.getElementById('countryCodeSelect').addEventListener('change', function () {

    const selectedOption = this.options[this.selectedIndex];

    // Replace visible text with value (e.g. +91)
    selectedOption.text = selectedOption.value;
});

$(document).ready(function () {
    $("#Nationality").select2({
        placeholder: "Select Nationality",
        allowClear: true,
        theme: "bootstrap-5",
        height: "resolve",
    });
});
function loadState(country, selectedState = null, stateId, cityId) {
    var stateSelect = $(stateId);
    stateSelect.empty();
    stateSelect.append($('<option selected value="">Select State</option>'));
    $(cityId).empty();
    $(cityId).append($('<option selected value="">Select City</option>'));
    if (country === "") return;
    return $.ajax({
        url: '/api/Values/GetStateSelectList',
        type: 'GET',
        data: { country: country },
        success: function (data) {
            $.each(data, function (index, value) {
                stateSelect.append($('<option></option>').val(value.value).text(value.text));
            });
            if (selectedState && stateSelect.find(`option[value='${selectedState}']`).length) {
                stateSelect.val(selectedState);
            }
        },
        error: function (xhr, status, error) {
            console.error("Error fetching states: " + error);
        }
    });
}
function loadCity(state, selectedCity = null, id) {
    var citySelect = $(id);
    citySelect.empty();
    citySelect.append($('<option selected value="">Select City</option>'));
    if (state === "") return;
    return $.ajax({
        url: '/api/Values/GetCitySelectList',
        type: 'GET',
        data: { state: state },
        success: function (data) {
            $.each(data, function (index, value) {
                citySelect.append($('<option></option>').val(value.value).text(value.text));
            });
            if (selectedCity && citySelect.find(`option[value='${selectedCity}']`).length) {
                citySelect.val(selectedCity);
            }
        },
        error: function (xhr, status, error) {
            console.error("Error fetching states: " + error);
        }
    });
}

$("#CurrentAddress_Country").on("change", function () {
    loadState($(this).val(), null, '#CurrentAddress_State', '#CurrentAddress_City');
});
$("#PermanentAddress_Country").on("change", function () {
    loadState($(this).val(), null, '#PermanentAddress_State', '#PermanentAddress_City');
});

$("#CurrentAddress_State").on("change", function () {
    loadCity($(this).val(), null, '#CurrentAddress_City');
});

$("#PermanentAddress_State").on("change", function () {
    loadCity($(this).val(), null, '#PermanentAddress_City');
});

$('#sameAddress').on('change', async function () {

    if ($(this).is(':checked')) {

        const country = $('#CurrentAddress_Country').val();
        const state = $('#CurrentAddress_State').val();
        const city = $('#CurrentAddress_City').val();

        $('#PermanentAddress_AddressLine').val($('#CurrentAddress_AddressLine').val());

        $('#PermanentAddress_PinCode').val($('#CurrentAddress_PinCode').val());

        // Only trigger country change
        $('#PermanentAddress_Country')
            .val(country)
            .trigger('change');

        // After state loads, set state + city
        await loadState(country, state, '#PermanentAddress_State', '#PermanentAddress_City');
        await loadCity(state, city, '#PermanentAddress_City');
    } else {

        $('#PermanentAddress_AddressLine, #PermanentAddress_PinCode').val('');

        $('#PermanentAddress_Country').val(null).trigger('change');

        $('#PermanentAddress_State').empty().append('<option value="">Select State</option>').val(null);
        $('#PermanentAddress_City').empty().append('<option value="">Select City</option>').val(null);
    }
});
//#endregion


$("#toggleStatusBtn").click(function () {

    let btn = $(this);
    let empId = btn.data("id");
    let currentStatus = btn.data("status");

    let isDisabling = currentStatus === "Active";

    Swal.fire({
        title: "Are you sure?",
        text: isDisabling
            ? "This will disable the employee."
            : "This will enable the employee.",
        icon: "warning",
        showCancelButton: true,
        confirmButtonText: isDisabling
            ? "Yes, disable!"
            : "Yes, enable!"
    }).then((result) => {

        if (result.isConfirmed) {

            Swal.showLoading();

            $.ajax({
                url: '/Employees/ToggleEmployeeStatus',
                type: 'POST',
                data: { id: empId },

                success: function (res) {
                    Swal.fire("Success", res.message, "success")
                        .then(() => location.reload());
                },

                error: function () {
                    Swal.fire("Error", "Something went wrong", "error");
                }
            });
        }
    });
});