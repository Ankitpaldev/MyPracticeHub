window.EcommerceUI = (function () {
    function getAntiforgeryHeader() {
        const token = $('input[name="__RequestVerificationToken"]').first().val();
        return token ? { RequestVerificationToken: token } : {};
    }

    function escapeHtml(value) {
        if (value === null || value === undefined) return "";
        return String(value)
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#39;");
    }

    function formatCurrency(val) {
        const num = Number(val);
        if (isNaN(num)) return "$0.00";
        return new Intl.NumberFormat("en-US", { style: "currency", currency: "USD" }).format(num);
    }

    function formatDate(isoStr) {
        if (!isoStr) return "-";
        const d = new Date(isoStr);
        if (isNaN(d.getTime())) return "-";
        return d.toLocaleDateString("en-US", { year: "numeric", month: "short", day: "numeric" });
    }

    function formatDateTime(isoStr) {
        if (!isoStr) return "-";
        const d = new Date(isoStr);
        if (isNaN(d.getTime())) return "-";
        return d.toLocaleString("en-US", { year: "numeric", month: "short", day: "numeric", hour: "2-digit", minute: "2-digit" });
    }

    function showToast(message, type) {
        let $container = $("#ecomToastContainer");
        if ($container.length === 0) {
            $("body").append('<div class="toast-container position-fixed bottom-0 end-0 p-3" id="ecomToastContainer" style="z-index: 1090;"></div>');
            $container = $("#ecomToastContainer");
        }

        const bgClass = type === "success"
            ? "text-bg-success"
            : type === "warning"
                ? "text-bg-warning"
                : "text-bg-danger";

        const icon = type === "success"
            ? "bi-check-circle-fill"
            : type === "warning"
                ? "bi-exclamation-circle-fill"
                : "bi-x-octagon-fill";

        const $toast = $(`
            <div class="toast align-items-center ${bgClass} border-0 shadow" role="alert" aria-live="assertive" aria-atomic="true">
                <div class="d-flex">
                    <div class="toast-body d-flex align-items-center gap-2">
                        <i class="bi ${icon}"></i>
                        <span>${escapeHtml(message)}</span>
                    </div>
                    <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Close"></button>
                </div>
            </div>`);

        $container.append($toast);
        const instance = new bootstrap.Toast($toast[0], { delay: 3500 });
        instance.show();
        $toast.on("hidden.bs.toast", function () { $(this).remove(); });
    }

    function extractApiError(xhr, fallback) {
        const json = xhr.responseJSON;
        if (json) {
            if (Array.isArray(json.errors) && json.errors.length > 0) {
                return json.errors.join(" ");
            }
            if (json.message) return json.message;
        }
        return fallback || "An error occurred while processing your request.";
    }

    function handleAjaxError(xhr, fallback) {
        if (xhr.status === 0) {
            showToast("Network connection failed. Please check your connection.", "danger");
            return;
        }
        if (xhr.status === 401) {
            showToast("Please sign in to continue.", "warning");
            setTimeout(function () {
                window.location.href = "/Account/Login?ReturnUrl=" + encodeURIComponent(window.location.pathname + window.location.search);
            }, 900);
            return;
        }
        if (xhr.status === 403) {
            showToast("You do not have permission to perform this action.", "danger");
            return;
        }
        if (xhr.status === 404) {
            showToast(extractApiError(xhr, "Requested resource was not found."), "warning");
            return;
        }
        if (xhr.status === 400 || xhr.status === 409) {
            showToast(extractApiError(xhr, fallback), "danger");
            return;
        }
        if (xhr.status >= 500) {
            showToast("A server error occurred. Please try again shortly.", "danger");
            return;
        }
        showToast(fallback || "Request failed.", "danger");
    }

    function updateCartBadge(count) {
        $(".js-cart-count-badge").text(count ?? 0);
    }

    function refreshCartBadge() {
        $.ajax({
            url: "/api/cart",
            type: "GET",
            dataType: "json",
            success: function (res) {
                if (res && res.success && res.data) {
                    updateCartBadge(res.data.totalItems);
                }
            }
        });
    }

    function renderOrderStatusBadge(status) {
        const map = {
            1: { label: "Pending", cls: "bg-secondary-subtle text-secondary" },
            2: { label: "Confirmed", cls: "bg-info-subtle text-info" },
            3: { label: "Processing", cls: "bg-primary-subtle text-primary" },
            4: { label: "Shipped", cls: "bg-warning-subtle text-warning" },
            5: { label: "Delivered", cls: "bg-success-subtle text-success" },
            6: { label: "Cancelled", cls: "bg-danger-subtle text-danger" },
            7: { label: "Returned", cls: "bg-dark-subtle text-dark" }
        };
        const info = map[status] || { label: "Unknown", cls: "bg-secondary-subtle text-secondary" };
        return `<span class="badge ${info.cls}">${info.label}</span>`;
    }

    function renderPaymentStatusBadge(status) {
        const map = {
            1: { label: "Pending", cls: "bg-warning-subtle text-warning" },
            2: { label: "Successful", cls: "bg-success-subtle text-success" },
            3: { label: "Failed", cls: "bg-danger-subtle text-danger" },
            4: { label: "Refunded", cls: "bg-info-subtle text-info" }
        };
        const info = map[status] || { label: "Unknown", cls: "bg-secondary-subtle text-secondary" };
        return `<span class="badge ${info.cls}">${info.label}</span>`;
    }

    return {
        getAntiforgeryHeader,
        escapeHtml,
        formatCurrency,
        formatDate,
        formatDateTime,
        showToast,
        extractApiError,
        handleAjaxError,
        updateCartBadge,
        refreshCartBadge,
        renderOrderStatusBadge,
        renderPaymentStatusBadge
    };
})();
