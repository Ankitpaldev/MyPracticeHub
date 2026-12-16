$(function () {
    const ui = window.EcommerceUI;

    // ---------------------------------------------------------
    // Admin Product Management (/Admin/EcommerceAdmin/Products)
    // ---------------------------------------------------------
    if ($("#adminProductsBody").length > 0) {
        const modal = new bootstrap.Modal(document.getElementById("adminProductModal"));
        const pState = { search: "", categoryId: "", pageNumber: 1, pageSize: 10 };

        loadAdminProducts();

        $("#addProductBtn").on("click", function () {
            $("#adminProductForm")[0].reset();
            $("#prodId").val("");
            $("#prodIsActive").prop("checked", true);
            $("#prodImageUrl").val("/images/products/keyboard.svg");
            $("#adminProductModalLabel").text("Add Product");
            $("#adminProductAlert").addClass("d-none").text("");
            modal.show();
        });

        $("#adminProdFilterBtn").on("click", function () {
            pState.search = $("#adminProdSearch").val().trim();
            pState.categoryId = $("#adminProdCategory").val();
            pState.pageNumber = 1;
            loadAdminProducts();
        });

        $("#adminProductForm").on("submit", function (e) {
            e.preventDefault();
            const id = $("#prodId").val();
            const isEdit = Boolean(id);
            const discountRaw = $("#prodDiscountPrice").val().trim();

            const payload = {
                productName: $("#prodName").val().trim(),
                description: $("#prodDescription").val().trim(),
                categoryId: parseInt($("#prodCategoryId").val(), 10),
                sku: $("#prodSku").val().trim(),
                price: parseFloat($("#prodPrice").val()),
                discountPrice: discountRaw === "" ? null : parseFloat(discountRaw),
                stockQuantity: parseInt($("#prodStock").val(), 10),
                imageUrl: $("#prodImageUrl").val().trim() || "/images/products/keyboard.svg",
                isActive: $("#prodIsActive").is(":checked")
            };

            $.ajax({
                url: isEdit ? `/api/products/${id}` : "/api/products",
                type: isEdit ? "PUT" : "POST",
                contentType: "application/json",
                headers: ui.getAntiforgeryHeader(),
                data: JSON.stringify(payload),
                dataType: "json",
                success: function (res) {
                    modal.hide();
                    ui.showToast(res?.message || "Product saved.", "success");
                    loadAdminProducts();
                },
                error: function (xhr) {
                    const msg = ui.extractApiError(xhr, "Validation failed.");
                    $("#adminProductAlert").removeClass("d-none").text(msg);
                }
            });
        });

        function loadAdminProducts() {
            const query = { includeInactive: true, pageNumber: pState.pageNumber, pageSize: pState.pageSize };
            if (pState.search) query.search = pState.search;
            if (pState.categoryId) query.categoryId = pState.categoryId;

            $.ajax({
                url: "/api/products",
                type: "GET",
                data: query,
                dataType: "json",
                success: function (res) {
                    if (res && res.success && res.data) {
                        renderAdminProducts(res.data);
                    }
                },
                error: function (xhr) {
                    ui.handleAjaxError(xhr, "Failed to load products.");
                }
            });
        }

        function renderAdminProducts(paged) {
            const $tbody = $("#adminProductsBody");
            $tbody.empty();
            (paged.items || []).forEach(function (p) {
                const stockBadge = p.stockQuantity <= 5
                    ? `<span class="badge bg-danger-subtle text-danger">${p.stockQuantity} (Low)</span>`
                    : `<span class="badge bg-success-subtle text-success">${p.stockQuantity}</span>`;

                $tbody.append(`
                    <tr>
                        <td>#${p.productId}</td>
                        <td>
                            <div class="d-flex align-items-center gap-2">
                                <img src="${ui.escapeHtml(p.imageUrl)}" class="rounded border" style="width:40px;height:32px;object-fit:cover;" />
                                <div>
                                    <div class="fw-semibold">${ui.escapeHtml(p.productName)}</div>
                                    <small class="text-muted">${ui.escapeHtml(p.sku)}</small>
                                </div>
                            </div>
                        </td>
                        <td>${ui.escapeHtml(p.categoryName)}</td>
                        <td>${ui.formatCurrency(p.price)} ${p.discountPrice ? `<br/><small class="text-success">Sale: ${ui.formatCurrency(p.discountPrice)}</small>` : ""}</td>
                        <td>${stockBadge}</td>
                        <td>${p.isActive ? '<span class="badge bg-success-subtle text-success">Active</span>' : '<span class="badge bg-secondary-subtle text-secondary">Inactive</span>'}</td>
                        <td class="text-end text-nowrap">
                            <button type="button" class="btn btn-sm btn-outline-primary js-edit-prod" data-id="${p.productId}">Edit</button>
                            <button type="button" class="btn btn-sm btn-outline-danger js-del-prod" data-id="${p.productId}" data-name="${ui.escapeHtml(p.productName)}">Delete</button>
                        </td>
                    </tr>`);
            });

            $tbody.find(".js-edit-prod").on("click", function () {
                const id = parseInt($(this).data("id"), 10);
                $.getJSON(`/api/products/${id}`, function (res) {
                    const p = res.data;
                    $("#prodId").val(p.productId);
                    $("#prodName").val(p.productName);
                    $("#prodDescription").val(p.description);
                    $("#prodCategoryId").val(p.categoryId);
                    $("#prodSku").val(p.sku);
                    $("#prodPrice").val(p.price);
                    $("#prodDiscountPrice").val(p.discountPrice ?? "");
                    $("#prodStock").val(p.stockQuantity);
                    $("#prodImageUrl").val(p.imageUrl);
                    $("#prodIsActive").prop("checked", p.isActive);
                    $("#adminProductModalLabel").text(`Edit Product #${p.productId}`);
                    $("#adminProductAlert").addClass("d-none").text("");
                    modal.show();
                });
            });

            $tbody.find(".js-del-prod").on("click", function () {
                const id = parseInt($(this).data("id"), 10);
                const name = $(this).data("name");
                if (!confirm(`Delete product '${name}'?`)) return;
                $.ajax({
                    url: `/api/products/${id}`,
                    type: "DELETE",
                    headers: ui.getAntiforgeryHeader(),
                    dataType: "json",
                    success: function (res) {
                        ui.showToast(res?.message || "Product deleted.", "success");
                        loadAdminProducts();
                    },
                    error: function (xhr) {
                        ui.handleAjaxError(xhr, "Unable to delete product.");
                    }
                });
            });
        }
    }

    // ---------------------------------------------------------
    // Admin Order Management (/Admin/EcommerceAdmin/Orders)
    // ---------------------------------------------------------
    if ($("#adminOrdersBody").length > 0) {
        const oState = { orderNumber: "", orderStatus: "", fromDate: "", toDate: "", pageNumber: 1, pageSize: 10 };
        loadAdminOrders();

        $("#adminOrderFilterBtn").on("click", function () {
            oState.orderNumber = $("#adminOrderSearch").val().trim();
            oState.orderStatus = $("#adminOrderStatusFilter").val();
            oState.fromDate = $("#adminOrderFromDate").val();
            oState.toDate = $("#adminOrderToDate").val();
            oState.pageNumber = 1;
            loadAdminOrders();
        });

        $("#adminOrderResetBtn").on("click", function () {
            oState.orderNumber = "";
            oState.orderStatus = "";
            oState.fromDate = "";
            oState.toDate = "";
            oState.pageNumber = 1;
            $("#adminOrderSearch, #adminOrderStatusFilter, #adminOrderFromDate, #adminOrderToDate").val("");
            loadAdminOrders();
        });

        function loadAdminOrders() {
            const query = { pageNumber: oState.pageNumber, pageSize: oState.pageSize };
            if (oState.orderNumber) query.orderNumber = oState.orderNumber;
            if (oState.orderStatus) query.orderStatus = oState.orderStatus;
            if (oState.fromDate) query.fromDate = oState.fromDate;
            if (oState.toDate) query.toDate = oState.toDate;

            $.ajax({
                url: "/api/orders",
                type: "GET",
                data: query,
                dataType: "json",
                success: function (res) {
                    if (res && res.success && res.data) {
                        renderAdminOrders(res.data);
                    }
                },
                error: function (xhr) {
                    ui.handleAjaxError(xhr, "Unable to load orders.");
                }
            });
        }

        function renderAdminOrders(paged) {
            const $tbody = $("#adminOrdersBody");
            $tbody.empty();

            const items = paged.items || [];
            if (items.length === 0) {
                $tbody.append('<tr><td colspan="7" class="text-center text-muted py-4">No orders match the current filters.</td></tr>');
                $("#adminOrdersPagination").empty();
                return;
            }

            items.forEach(function (o) {
                const disabledAttr = (o.orderStatus === 6 || o.orderStatus === 7) ? "disabled" : "";
                $tbody.append(`
                    <tr>
                        <td class="fw-bold"><a href="/Order/Details/${o.orderId}" class="text-decoration-none">${ui.escapeHtml(o.orderNumber)}</a></td>
                        <td>
                            <div class="fw-semibold">${ui.escapeHtml(o.customerName)}</div>
                            <small class="text-muted">${ui.escapeHtml(o.customerEmail)}</small>
                        </td>
                        <td>${ui.formatDateTime(o.orderDate)}</td>
                        <td class="fw-bold">${ui.formatCurrency(o.totalAmount)}</td>
                        <td>${ui.renderPaymentStatusBadge(o.paymentStatus)}</td>
                        <td>${ui.renderOrderStatusBadge(o.orderStatus)}</td>
                        <td class="text-end">
                            <div class="d-inline-flex gap-1 align-items-center">
                                <select class="form-select form-select-sm js-admin-status-select" data-id="${o.orderId}" style="width: 135px;" ${disabledAttr}>
                                    <option value="1" ${o.orderStatus === 1 ? "selected" : ""}>Pending</option>
                                    <option value="2" ${o.orderStatus === 2 ? "selected" : ""}>Confirmed</option>
                                    <option value="3" ${o.orderStatus === 3 ? "selected" : ""}>Processing</option>
                                    <option value="4" ${o.orderStatus === 4 ? "selected" : ""}>Shipped</option>
                                    <option value="5" ${o.orderStatus === 5 ? "selected" : ""}>Delivered</option>
                                    <option value="6" ${o.orderStatus === 6 ? "selected" : ""}>Cancelled</option>
                                    <option value="7" ${o.orderStatus === 7 ? "selected" : ""}>Returned</option>
                                </select>
                                <a href="/Order/Details/${o.orderId}" class="btn btn-sm btn-outline-primary">View</a>
                            </div>
                        </td>
                    </tr>`);
            });

            $tbody.find(".js-admin-status-select").on("change", function () {
                const orderId = parseInt($(this).data("id"), 10);
                const newStatus = parseInt($(this).val(), 10);
                $.ajax({
                    url: `/api/orders/${orderId}/status`,
                    type: "PUT",
                    contentType: "application/json",
                    headers: ui.getAntiforgeryHeader(),
                    data: JSON.stringify({ orderStatus: newStatus }),
                    dataType: "json",
                    success: function (res) {
                        ui.showToast(res?.message || "Order status updated.", "success");
                        loadAdminOrders();
                    },
                    error: function (xhr) {
                        ui.handleAjaxError(xhr, "Unable to update order status.");
                        loadAdminOrders();
                    }
                });
            });

            const $ul = $("#adminOrdersPagination");
            $ul.empty();
            if (paged.totalPages > 1) {
                for (let i = 1; i <= paged.totalPages; i++) {
                    $ul.append(`<li class="page-item ${i === paged.pageNumber ? "active" : ""}"><button type="button" class="page-link" data-page="${i}">${i}</button></li>`);
                }
                $ul.find("button.page-link").on("click", function () {
                    oState.pageNumber = parseInt($(this).data("page"), 10);
                    loadAdminOrders();
                });
            }
        }
    }
});
