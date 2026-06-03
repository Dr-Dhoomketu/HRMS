/* ============================================================
   HRMS SITE.JS — Global Application Scripts
   ============================================================ */

$(document).ready(function () {

	// ── Bootstrap Tooltips ──────────────────────────────────
	document.querySelectorAll('[data-bs-toggle="tooltip"]').forEach(function (el) {
		new bootstrap.Tooltip(el);
	});

	// ── Feather Icons ───────────────────────────────────────
	if (typeof feather !== 'undefined') feather.replace();

	// ── DataTables ──────────────────────────────────────────
	$('table.dataTableEnable').each(function () {
		if (!$.fn.DataTable.isDataTable(this)) {
			$(this).DataTable({
				responsive: false,
				language: {
					search: '',
					searchPlaceholder: 'Search...',
					lengthMenu: 'Show _MENU_ entries',
					info: 'Showing _START_ to _END_ of _TOTAL_ entries',
					paginate: {
						previous: '<i class="ti ti-chevron-left"></i>',
						next: '<i class="ti ti-chevron-right"></i>'
					}
				},
				dom: '<"dt-top d-flex flex-wrap align-items-center justify-content-between mb-3"lBf>rt<"dt-bottom d-flex align-items-center justify-content-between mt-3"ip>'
			});
		}
	});

	// ── Number Input Guards ─────────────────────────────────
	$(document).on('keydown', '.only-numbers', function (e) {
		if (['e', 'E', '+', '-', '.'].includes(e.key)) e.preventDefault();
	});
	$(document).on('input', '.only-numbers', function () {
		this.value = this.value.replace(/[eE+\-.]/g, '');
	});

	$(document).on('input', '.only-decimals', function () {
		let v = this.value;
		if (v.startsWith('.')) { this.value = '0' + v; return; }
		if (/^\d*\.?\d{0,2}$/.test(v)) return;
		v = v.replace(/[^0-9.]/g, '').replace(/(\..*?)\..*/g, '$1');
		if (v.includes('.')) {
			let [i, d] = v.split('.');
			v = i + '.' + d.substring(0, 2);
		}
		this.value = v;
	});
	$(document).on('keydown', '.only-decimals', function (e) {
		if (['e', 'E', '+', '-'].includes(e.key)) e.preventDefault();
	});

	// ── Flatpickr Defaults ──────────────────────────────────
	$('.dateInput').flatpickr({
		dateFormat: 'Y-m-d',
		static: true,
		allowInput: true,
		altInput: true,
		altFormat: 'F j, Y'
	});
	$('.datetimeInput').flatpickr({
		enableTime: true,
		dateFormat: 'Y-m-d H:i',
		static: true,
		allowInput: true,
		altInput: true,
		altFormat: 'F j, Y, h:i K'
	});
	$('.timeInput').flatpickr({
		enableTime: true,
		noCalendar: true,
		dateFormat: 'H:i',
		static: true,
		allowInput: true,
		altInput: true,
		altFormat: 'h:i K'
	});
	$('.timeOnlyInput').flatpickr({
		enableTime: true,
		noCalendar: true,
		dateFormat: 'H:i',
		time_24hr: true,
		static: true
	});

	// ── Animated Counter ────────────────────────────────────
	$('[data-counter]').each(function () {
		const el = this;
		const target = parseInt(el.getAttribute('data-counter'), 10);
		let current = 0;
		const step = Math.ceil(target / 40);
		const timer = setInterval(function () {
			current = Math.min(current + step, target);
			el.textContent = current.toLocaleString();
			if (current >= target) clearInterval(timer);
		}, 30);
	});

});
