$(function () {
    const ui = window.EcommerceUI;
    let currentStep = 1;
    let isSubmitting = false;

    showStep(1);

    $(".js-next-step").on("click", function () {
        const next = parseInt($(this).data("next"), 10);
        if (!validateStep(currentStep)) return;
        if (next === 4) {
            populateReviewSummary();
        }
        showStep(next);
    });

    $(".js-prev-step").on("click", function () {
        const prev = parseInt($(this).data("prev"), 10);
        showStep(prev);
    });

    $("input[name='PaymentMethod']").on("change", function () {
        const isOnline = $(this).val() === "2";
        if (isOnline) {
            $("#simulatedPaymentOptions").removeClass("d-none");
        } else {
            $("#simulatedPaymentOptions").addClass("d-none");
            $("#chkSimulateFailure").prop("checked", false);
        }
    });

    $("#checkoutForm").on("submit", function (e) {
        e.preventDefault();
        if (isSubmitting) return;
        if (!validateStep(2) || !validateStep(3)) return;

        isSubmitting = true;
        $("#placeOrderBtn").prop("disabled", true);
        $("#placeOrderSpinner").removeClass("d-none");
        $("#checkoutErrorAlert").addClass("d-none").text("");

        const payload = {
            fullName: $("#chkFullName").val().trim(),
            email: $("#chkEmail").val().trim(),
            phoneNumber: $("#chkPhoneNumber").val().trim(),
            addressLine1: $("#chkAddress1").val().trim(),
            addressLine2: $("#chkAddress2").val().trim() || null,
            city: $("#chkCity").val().trim(),
            state: $("#chkState").val().trim(),
            postalCode: $("#chkPostalCode").val().trim(),
            country: $("#chkCountry").val().trim(),
            paymentMethod: parseInt($("input[name='PaymentMethod']:checked").val(), 10),
            simulatePaymentFailure: $("#chkSimulateFailure").is(":checked"),
            idempotencyKey: $("#chkIdempotencyKey").val(),
            notes: $("#chkNotes").val().trim() || null
        };

        $.ajax({
            url: "/api/checkout",
            type: "POST",
            contentType: "application/json",
            headers: ui.getAntiforgeryHeader(),
            data: JSON.stringify(payload),
            dataType: "json",
            success: function (res) {
                if (res && res.success && res.data) {
                    ui.updateCartBadge(0);
                    window.location.href = `/Checkout/Confirmation?orderId=${res.data.orderId}`;
                    return;
                }
                $("#checkoutErrorAlert").removeClass("d-none").text(res?.message || "Unable to complete checkout.");
                isSubmitting = false;
                $("#placeOrderBtn").prop("disabled", false);
                $("#placeOrderSpinner").addClass("d-none");
            },
            error: function (xhr) {
                const msg = ui.extractApiError(xhr, "Checkout failed. Please review your details and stock availability.");
                $("#checkoutErrorAlert").removeClass("d-none").text(msg);
                ui.handleAjaxError(xhr, msg);
                isSubmitting = false;
                $("#placeOrderBtn").prop("disabled", false);
                $("#placeOrderSpinner").addClass("d-none");
            }
        });
    });

    function showStep(step) {
        currentStep = step;
        $(".checkout-step-pane").addClass("d-none");
        $(`#checkoutStep${step}`).removeClass("d-none");

        $(".checkout-step-pills .nav-link").each(function () {
            const s = parseInt($(this).data("step"), 10);
            $(this).removeClass("active completed");
            if (s === step) $(this).addClass("active");
            else if (s < step) $(this).addClass("completed");
        });
    }

    function validateStep(step) {
        let valid = true;
        $(`#checkoutStep${step} .is-invalid`).removeClass("is-invalid");

        if (step === 2) {
            const name = $("#chkFullName").val().trim();
            const email = $("#chkEmail").val().trim();
            const phone = $("#chkPhoneNumber").val().trim();

            if (name.length < 2) { $("#chkFullName").addClass("is-invalid"); valid = false; }
            if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) { $("#chkEmail").addClass("is-invalid"); valid = false; }
            if (!/^\+?[0-9\s\-\(\)]{7,20}$/.test(phone)) { $("#chkPhoneNumber").addClass("is-invalid"); valid = false; }
        }

        if (step === 3) {
            ["#chkAddress1", "#chkCity", "#chkState", "#chkPostalCode", "#chkCountry"].forEach(function (sel) {
                if (!$(sel).val().trim()) {
                    $(sel).addClass("is-invalid");
                    valid = false;
                }
            });
        }

        if (!valid) {
            ui.showToast("Please complete all required fields cleanly before continuing.", "warning");
        }
        return valid;
    }

    function populateReviewSummary() {
        $("#reviewCustomer").text(`${$("#chkFullName").val().trim()} (${$("#chkEmail").val().trim()}, ${$("#chkPhoneNumber").val().trim()})`);
        const addr2 = $("#chkAddress2").val().trim();
        $("#reviewAddress").text(
            `${$("#chkAddress1").val().trim()}${addr2 ? ", " + addr2 : ""}, ${$("#chkCity").val().trim()}, ${$("#chkState").val().trim()} ${$("#chkPostalCode").val().trim()}, ${$("#chkCountry").val().trim()}`);
    }
});
