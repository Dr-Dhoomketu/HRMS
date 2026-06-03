$(document).ready(function () {

    // =========================
    // EMAIL VALIDATION (REQUIRED)
    // =========================
    $(document).on("blur keyup", "#Email", function () {

        let email = $(this).val().trim();
        let span = $("span[data-valmsg-for='Email']");
        let regex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

        span.text(""); // clear previous error

        // ❌ Blank not allowed
        if (email === "") {
            span.text("Email is required").css("color", "red");
            return;
        }

        // ❌ Invalid format
        if (!regex.test(email)) {
            span.text("Invalid email format").css("color", "red");
        }
    });

    // =========================
    // PHONE VALIDATION (8–15 digits)
    // =========================
    $(document).on("blur", "#PhoneNumber", function () {

        let phone = $(this).val().trim();
        let span = $("span[data-valmsg-for='PhoneNumber']");

        span.text("");

        if (phone === "") {
            span.text("Phone number is required").css("color", "red");
            return;
        }

        if (!/^[0-9]{8,15}$/.test(phone)) {
            span.text("Phone number must be 8–15 digits").css("color", "red");
        }
    });

    // =========================
    // GSTIN VALIDATION
    // =========================
    $(document).on("blur", "#GSTIN", function () {

        let gstin = $(this).val().toUpperCase();
        $(this).val(gstin);

        let span = $("span[data-valmsg-for='GSTIN']");
        let pattern = /^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z][1-9A-Z]Z[0-9A-Z]$/;

        span.text("");

        if (gstin === "") {
            span.text("GSTIN is required").css("color", "red");
            return;
        }

        if (!pattern.test(gstin)) {
            span.text("Invalid GSTIN format").css("color", "red");
        }
    });

});
