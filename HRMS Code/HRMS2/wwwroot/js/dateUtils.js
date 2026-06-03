// Convert decimal hours → HH: MM
function formatHoursToHHMM(decimalHours) {
    if (!decimalHours || isNaN(decimalHours)) return "00:00";

    let totalMinutes = Math.round(decimalHours * 60);
    let hh = Math.floor(totalMinutes / 60);
    let mm = totalMinutes % 60;

    return `${String(hh).padStart(2, "0")}:${String(mm).padStart(2, "0")}`;
}

// Calculate decimal hours between dates
function calculateHours(fromDateStr, toDateStr) {
    if (!fromDateStr || !toDateStr) return 0;

    let from = new Date(fromDateStr);
    let to = new Date(toDateStr);

    let diffMs = to - from;
    let hours = diffMs / (1000 * 60 * 60);

    return hours < 0 ? 0 : hours;
}

// Enforce max allowed day difference (default = 3 days)
function enforceMaxDays(fromDateStr, toDateStr, maxDays = 3) {

    if (!fromDateStr || !toDateStr) return toDateStr;

    let from = new Date(fromDateStr);
    let to = new Date(toDateStr);

    if (maxDays > 0) {
        let maxTo = new Date(from);
        maxTo.setDate(maxTo.getDate() + maxDays);

        if (to > maxTo) {
            return maxTo.toISOString().slice(0, 16); // yyyy-MM-ddTHH:mm
        }
    }

    return toDateStr;
}

//Set label next to input control
function updateLabelValueFor(inputSelector, formattedValue) {
    $(inputSelector)
        .find(".labelValue")
        .text(`${formattedValue}`);
}


/** 
 * Calculates and updates actual hours visually + raw value.
 * 
 * @param {string} fromSelector    - "#FromDate"
 * @param {string} toSelector      - "#ToDate"
 * @param {string} hoursSelector   - "#ActualHours"
 * @param {string} updateLabelValueSelector - "#LabelToShowthe formatted hours"
 * @param {number} maxDays         - Max allowed days difference
 */
function processHourCalculation(fromSelector, toSelector, hoursSelector, updateLabelValueSelector, maxDays = 0) {

    let fromVal = $(fromSelector).val();
    let toVal = $(toSelector).val();

    // Apply max days rule
    let adjustedTo = enforceMaxDays(fromVal, toVal, maxDays);

    if (adjustedTo !== toVal) {
        $(toSelector).val(adjustedTo);
    }

    // Calculate decimal hours
    let hours = calculateHours(fromVal, adjustedTo);

    // Store raw decimal
    $(hoursSelector).val(hours.toFixed(2));

    // Format to HH:MM for visibility
    let formatted = formatHoursToHHMM(hours);

    // Update visible label
    updateLabelValueFor(updateLabelValueSelector, formatted);

    return hours; // optional output
}

function calculateHalfFullDay(hours) {
    let half = 0;
    let full = 0;

    if (hours >= 8) full = 1;
    else if (hours >= 4) half = 1;

    return { half, full };
}

/**
 * Update half and full day inputs and their labels
 * 
 * @param {string} halfInputSelector - selector for hidden HalfDay input
 * @param {string} fullInputSelector - selector for hidden FullDay input
 * @param {string} halfLabelSelector - selector for HalfDay label wrapper
 * @param {string} fullLabelSelector - selector for FullDay label wrapper
 * @param {number|string} halfValue - value to set for HalfDay
 * @param {number|string} fullValue - value to set for FullDay
 */
function updateHalfFullLabels(halfInputSelector, fullInputSelector, halfLabelSelector, fullLabelSelector, halfValue, fullValue) {
    $(halfInputSelector).val(halfValue);
    $(fullInputSelector).val(fullValue);

    $(halfLabelSelector).find(".labelValue").text(`${halfValue}`);
    $(fullLabelSelector).find(".labelValue").text(`${fullValue}`);
}

/**
 * Update Minimum / Maximum hours and Hour Slabs labels
 *
 * @param {string} minLabelSelector
 * @param {string} maxLabelSelector
 * @param {string} slabLabelSelector
 * @param {number|string} minHours
 * @param {number|string} maxHours
 * @param {number|string} slabValue
 */
function updatePolicyLabels(minLabelSelector, maxLabelSelector, slabLabelSelector, minHours, maxHours, slabValue) {
    $(minLabelSelector).find(".labelValue").text(minHours ?? "");
    $(maxLabelSelector).find(".labelValue").text(maxHours ?? "");

    // You can change this formatting as you like:
    // e.g. show "0.5 day" or "0.5 hours" etc.
    $(slabLabelSelector).find(".labelValue").text(slabValue ?? "");
}

/** reset everything when no policy / error */
function resetPolicyLabelsAndDays(onlyDays = false) {
    $("#HalfDay").val(0);
    $("#FullDay").val(0);

    updateHalfFullLabels("#HalfDay", "#FullDay", "#HalfDayLabel", "#FullDayLabel", 0, 0);

    if (onlyDays) {
        $("#MinimumHoursLabel .labelValue").text("");
        $("#MaximumHoursLabel .labelValue").text("");
        $("#HourSlabsLabel   .labelValue").text("");
    }
}


