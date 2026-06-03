let selectedItems = {};

function openOverTimeModal(id, employeeId, departmentId, shiftId, overTimeDate, name, purpose, actualHours, overtimeHours) {
    $("#revisemodalId").val(id);
    $("#revisemodalEmployeeId").val(employeeId);
    $("#revisemodalDepartmentId").val(departmentId);
    $("#revisemodalShiftId").val(shiftId);
    $("#revisemodalOverTimeDate").val(overTimeDate);
    $("#revisemodalEmployeeName").val(name);
    $("#revisemodalPurpose").val(purpose);

    let picker = document.querySelector("#revisemodalOvertimeHours")._flatpickr;

    if (actualHours) {

        let time = actualHours.substring(0, 5);

        picker.setDate(time, true);

        picker.set("clickOpens", false);

        picker._input.setAttribute("readonly", true);

    } else {
        let time = overtimeHours.substring(0, 5);

        picker.setDate(time, true);
        picker.set("clickOpens", true);
        picker._input.removeAttribute("readonly");
    }
    // Open modal
    var modal = new bootstrap.Modal(document.getElementById('exampleModal'));
    modal.show();
}

function applyStatusFilter() {
    var table = $('table.dataTableEnable').DataTable();
    var selectedStatuses = [];

    $('.status-filter:checked').each(function () {
        selectedStatuses.push($(this).val());
    });

    if (selectedStatuses.length > 0) {

        var regex = '^(' + selectedStatuses.join('|') + ')$';

        table.column(8)
            .search(regex, true, false)
            .draw();

        $('#statusAll').removeClass('active');
    }
    else {
        table.column(8).search('').draw();
        $('#statusAll').addClass('active');
    }
}


$(document).ready(function () {
    $(document).on('change', '#departmentFilter', function () {

        var table = $('table.dataTableEnable').DataTable();

        var selectedText = $('#departmentFilter option:selected').text().trim();

        if (selectedText && selectedText !== "All Departments") {

            var regex = '^(' + selectedText + ')$';

            table.column(2)
                .search(regex, true, false)
                .draw();
        }
        else {
            table.column(2)
                .search('')
                .draw();
        }
    });
    $(document).on('change', '#shiftFilter', function () {

        var table = $('table.dataTableEnable').DataTable();

        var selectedText = $('#shiftFilter option:selected').text().trim();

        if (selectedText && selectedText !== "All Shifts") {

            var regex = '^(' + selectedText + ')$';

            table.column(3)
                .search(regex, true, false)
                .draw();
        }
        else {
            table.column(3)
                .search('')
                .draw();
        }
    });

    $(document).on('change', '.status-filter', function () {
        applyStatusFilter();
    });

    $('#statusAll').on('click', function () {

        $('.status-filter').prop('checked', false);

        $('#statusAll').addClass('active');

        var table = $('table.dataTableEnable').DataTable();
        table.column(8).search('').draw();
    });

    applyStatusFilter();

    document.getElementById('approveModal').addEventListener('show.bs.modal', function (event) {

        var button = event.relatedTarget;

        var id = button.getAttribute('data-id');
        var approverId = button.getAttribute('data-approverid');
        var approverLevel = button.getAttribute('data-approverlevel');
        var employeeName = button.getAttribute('data-employee');

        // Set values into modal inputs
        document.getElementById('modalId').value = id;
        document.getElementById('modalApproverId').value = approverId;
        document.getElementById('modalApproverLevel').value = approverLevel;
        document.getElementById('modalEmployeeName').value = employeeName;
    });


    //Select Row
    $(document).on('change', '.row-checkbox', function () {
        let id = $(this).val();

        if (!id) return;

        if ($(this).is(':checked')) {

            selectedItems[id] = {
                id: id,
                approverId: $(this).data('approverid'),
                approverLevel: $(this).data('approverlevel')
            };

        } else {
            delete selectedItems[id];
        }
    });

    //Toggle Select All
    $(document).on('change', '.row-checkbox', function () {

        let table = $('table.dataTableEnable').DataTable();
        let rows = table.rows({ page: 'current' }).nodes();

        let total = $('input.row-checkbox', rows).length;
        let checked = $('input.row-checkbox:checked', rows).length;

        let selectAll = $('#selectAll')[0]; // DOM element (important)

        if (checked === 0) {
            // ❌ none selected
            selectAll.checked = false;
            selectAll.indeterminate = false;
        }
        else if (checked === total) {
            // ✅ all selected
            selectAll.checked = true;
            selectAll.indeterminate = false;
        }
        else {
            // ➖ partial selection
            selectAll.checked = false;
            selectAll.indeterminate = true;
        }
    });

    $('#selectAll').on('click', function (e) {
        e.stopPropagation();
    });

    $('#selectAll').on('change', function (e) {
        let isChecked = $(this).is(':checked');
        let table = $('table.dataTableEnable').DataTable();

        //ONLY FILTERED ROWS
        table.rows({ search: 'applied' }).every(function () {

            let node = this.node();

            if (node) {
                let checkbox = $(node).find('.row-checkbox');
                let id = checkbox.val();
                if (!id) return;

                if (isChecked) {

                    selectedItems[id] = {
                        id: id,
                        approverId: checkbox.data('approverid'),
                        approverLevel: checkbox.data('approverlevel')
                    };

                } else {
                    delete selectedItems[id];
                }
            }
        });

        // update UI only for current page
        let rows = table.rows({ page: 'current' }).nodes();
        $('input.row-checkbox', rows).prop('checked', isChecked);
    });

    //Checkbox UI load
    $('table.dataTableEnable').on('draw.dt', function () {

        let table = $('table.dataTableEnable').DataTable();

        let rows = table.rows({ page: 'current' }).nodes();

        $('input.row-checkbox', rows).each(function () {

            let id = $(this).val();

            $(this).prop('checked', !!selectedItems[id]);

        });

    });

    $('table.dataTableEnable').on('draw.dt', function () {

        let table = $('table.dataTableEnable').DataTable();
        let rows = table.rows({ page: 'current' }).nodes();

        let total = $('input.row-checkbox', rows).length;
        let checked = $('input.row-checkbox:checked', rows).length;

        let selectAll = $('#selectAll')[0];

        if (checked === 0) {
            selectAll.checked = false;
            selectAll.indeterminate = false;
        }
        else if (checked === total) {
            selectAll.checked = true;
            selectAll.indeterminate = false;
        }
        else {
            selectAll.checked = false;
            selectAll.indeterminate = true;
        }
    });

    //Multi OT Approval Modal
    $('#multiApproveBtn').on('click', function () {

        if (Object.keys(selectedItems).length === 0) {
            alert("Please select at least one record");
            return;
        }

        // Set hidden field
        $('#selectedIdsInput').val(JSON.stringify(Object.values(selectedItems)));

        var modal = new bootstrap.Modal(document.getElementById('multiApproveModal'));
        modal.show();
    });
});
