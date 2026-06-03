function getNextSequencialCode(options) {
    const {
        fieldName,
        initialSequencialCodeState,
        companySelector,
        locationSelector,
        targetSelector,
        errorSelector,
        mergeError = false,
        onSuccess = null,
        onError = null
    } = options;

    const companyId = $(companySelector).val();
    const locationId = $(locationSelector).val();

    if (!fieldName || !companyId || !locationId)
        return;

    if (companyId == initialSequencialCodeState.companyId &&
        locationId == initialSequencialCodeState.locationId &&
        initialSequencialCodeState.seqCode) {
        $(targetSelector).val(initialSequencialCodeState.seqCode);
        if (errorSelector) $(errorSelector).text("");
        return;
    }

    $.ajax({
        url: "/NumberSeries/GetNextCode",
        type: "GET",
        data: {
            fieldName,
            companyId,
            locationId
        },
        success: function (res) {
            if (res.success) {
                $(targetSelector).val(res.code);
                if (errorSelector) $(errorSelector).text("");
                if (onSuccess) onSuccess(res.code);
            }
            else {
                // Create error message
                let msg = res.error;
                if (mergeError) {
                    msg = $(errorSelector).text() + " " + msg;
                }
                if (errorSelector) $(errorSelector).text(msg);
                $(targetSelector).val("");
                if (onError) onError(res.error);
            }
        },
        error: function () {
            let msg = "System error while generating code.";
            if (mergeError)
                msg = $(errorSelector).text() + " " + msg;
            if (errorSelector) $(errorSelector).text(msg);
            $(targetSelector).val("");
            if (onError) onError(msg);
        }
    });
}
