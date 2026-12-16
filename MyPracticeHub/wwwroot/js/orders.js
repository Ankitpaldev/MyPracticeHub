$(function () {
    const ui = window.EcommerceUI;

    if ($("#customerOrdersBody").length > 0) {
        const state = {
            orderNumber: "",
            orderStatus: "",
            fromDate: "",
            toDate: "",
            pageNumber: 1,
            pageSize: 10
        };

        loadOrders();

        $("#ordersFilterBtn").on("click", function () {
            state.orderNumber = $("#filterOrderNumber").val().trim();
            state.orderStatus = $("#filterOrderStatus").val();
            state.fromDate = $("#filterFromDate").val();
            state.toDate = $("#filterToDate").val();
            state.pageNumber = 1;
            loadOrders();
        });

        $("#ordersResetBtn").on("click", function () {
            state.orderNumber = "";
            state.orderStatus = "";
            state.fromDate = "";
            state.toDate = "";
            state.pageNumber = 1;
            $("#filterOrderNumber, #filterOrderStatus, #filterFromDate, #filterToDate").val("");
            loadOrders();
        });

        function loadOrders() {
            $("#ordersLoadingOverlay").removeClass("d-none");
            const query = { pageNumber: state.pageNumber, pageSize: state.pageSize };
            if (state.orderNumber) query.orderNumber = state.orderNumber;
            if (state.orderStatus) query.orderStatus = state.orderStatus;
            if (state.fromDate) query.fromDate = state.fromDate;
            if (state.toDate) query.toDate = state.toDate;

            $.ajax({
                url: "/api/orders",
                type: "GET",
                data: query,
                dataType: "json",
                success: function (res) {
                    if (res && res.success && res.data) {
                        renderOrders(res.data);
                    }
                },
                error: function (xhr) {
                    ui.handleAjaxError(xhr, "Unable to load your orders.");
                },
                complete: function () {
                    $("#ordersLoadingOverlay").addClass("d-none");
                }
            });
        }

        function renderOrders(paged) {
            const $tbody = $("#customerOrdersBody");
            const items = paged.items || [];
            $tbody.empty();

            if (items.length === 0) {
                $("#ordersTableWrap").addClass("d-none");
                $("#ordersEmptyState").removeClass("d-none");
                $("#ordersPagination").empty();
                return;
            }

            $("#ordersTableWrap").removeClass("d-none");
            $("#ordersEmptyState").addClass("d-none");

            items.forEach(function (o) {
                const cancelBtn = o.canCancel
                    ? `<button type="button" class="btn btn-sm btn-outline-danger js-cancel-order" data-id="${o.orderId}" data-number="${ui.escapeHtml(o.orderNumber)}">Cancel</button>`
                    : "";

                $tbody.append(`
                    <tr>
                        <td class="fw-bold"><a href="/Order/Details/${o.orderId}" class="text-decoration-none">${ui.escapeHtml(o.orderNumber)}</a></td>
                        <td>${ui.formatDateTime(o.orderDate)}</td>
                        <td>${o.itemCount} item${o.itemCount === 1 ? "" : "s"}</td>
                        <td class="fw-bold">${ui.formatCurrency(o.totalAmount)}</td>
                        <td>${ui.renderPaymentStatusBadge(o.paymentStatus)}</td>
                        <td>${ui.renderOrderStatusBadge(o.orderStatus)}</td>
                        <td class="text-end text-nowrap">
                            <a href="/Order/Details/${o.orderId}" class="btn btn-sm btn-outline-primary">Details</a>
                            ${cancelBtn}
                        </td>
                    </tr>`);
            });

            $tbody.find(".js-cancel-order").on("click", function () {
                const id = parseInt($(this).data("id"), 10);
                const number = $(this).data("number");
                if (!confirm(`Cancel order ${number}? Inventory will be restored automatically.`)) return;
                cancelOrder(id, loadOrders);
            });

            renderPagination(paged);
        }

        function renderPagination(paged) {
            const $ul = $("#ordersPagination");
            $ul.empty();
            if (paged.totalPages <= 1) return;

            for (let i = 1; i <= paged.totalPages; i++) {
                $ul.append(`<li class="page-item ${i === paged.pageNumber ? "active" : ""}"><button type="button" class="page-link" data-page="${i}">${i}</button></li>`);
            }
            $ul.find("button.page-link").on("click", function () {
                state.pageNumber = parseInt($(this).data("page"), 10);
                loadOrders();
            });
        }
    }

    // Order Details / Confirmation actions (Cancel & Retry Payment)
    $(".js-cancel-order-detail").on("click", function () {
        const id = parseInt($(this).data("order-id"), 10);
        const number = $(this).data("order-number");
        if (!confirm(`Cancel order ${number}? Stock will be restored if applicable.`)) return;
        cancelOrder(id, function () { window.location.reload(); });
    });

    $(".js-retry-payment").on("click", function () {
        const $btn = $(this);
        const orderId = parseInt($btn.data("order-id"), 10);
        const simulateSuccess = $btn.data("simulate-success") !== false;

        $btn.prop("disabled", true);
        $.ajax({
            url: "/api/payments/initiate",
            type: "POST",
            contentType: "application/json",
            headers: ui.getAntiforgeryHeader(),
            data: JSON.stringify({ orderId, simulateSuccess }),
            dataType: "json",
            success: function (res) {
                ui.showToast(res?.message || "Payment processed.", simulateSuccess ? "success" : "warning");
                setTimeout(function () { window.location.reload(); }, 700);
            },
            error: function (xhr) {
                ui.handleAjaxError(xhr, "Unable to process payment.");
                $btn.prop("disabled", false);
            }
        });
    });

    function cancelOrder(orderId, onSuccess) {
        $.ajax({
            url: `/api/orders/${orderId}/cancel`,
            type: "POST",
            headers: ui.getAntiforgeryHeader(),
            dataType: "json",
            success: function (res) {
                ui.showToast(res?.message || "Order cancelled.", "success");
                if (typeof onSuccess === "function") onSuccess();
            },
            error: function (xhr) {
                ui.handleAjaxError(xhr, "Unable to cancel order.");
            }
        });
    }
});
