$(function () {
    const ui = window.EcommerceUI;

    loadCart();

    $("#clearCartBtn").on("click", function () {
        if (!confirm("Clear all items from your shopping cart?")) return;

        $.ajax({
            url: "/api/cart",
            type: "DELETE",
            headers: ui.getAntiforgeryHeader(),
            dataType: "json",
            success: function (res) {
                if (res && res.success) {
                    renderCart(res.data || { items: [], totalItems: 0, subTotal: 0, discountAmount: 0, taxAmount: 0, shippingAmount: 0, grandTotal: 0 });
                    ui.showToast("Shopping cart cleared.", "success");
                }
            },
            error: function (xhr) {
                ui.handleAjaxError(xhr, "Unable to clear cart.");
            }
        });
    });

    function loadCart() {
        $("#cartLoadingOverlay").removeClass("d-none");

        $.ajax({
            url: "/api/cart",
            type: "GET",
            dataType: "json",
            success: function (res) {
                if (res && res.success && res.data) {
                    renderCart(res.data);
                }
            },
            error: function (xhr) {
                ui.handleAjaxError(xhr, "Unable to load shopping cart.");
            },
            complete: function () {
                $("#cartLoadingOverlay").addClass("d-none");
            }
        });
    }

    function updateItemQuantity(itemId, quantity) {
        $.ajax({
            url: `/api/cart/items/${itemId}`,
            type: "PUT",
            contentType: "application/json",
            headers: ui.getAntiforgeryHeader(),
            data: JSON.stringify({ quantity }),
            dataType: "json",
            success: function (res) {
                if (res && res.success && res.data) {
                    renderCart(res.data);
                }
            },
            error: function (xhr) {
                ui.handleAjaxError(xhr, "Could not update quantity.");
                loadCart();
            }
        });
    }

    function removeItem(itemId) {
        $.ajax({
            url: `/api/cart/items/${itemId}`,
            type: "DELETE",
            headers: ui.getAntiforgeryHeader(),
            dataType: "json",
            success: function (res) {
                if (res && res.success && res.data) {
                    renderCart(res.data);
                    ui.showToast("Item removed from cart.", "success");
                }
            },
            error: function (xhr) {
                ui.handleAjaxError(xhr, "Could not remove item.");
            }
        });
    }

    function renderCart(cart) {
        const items = cart.items || [];
        const $tbody = $("#cartItemsBody");
        $tbody.empty();

        ui.updateCartBadge(cart.totalItems || 0);
        $("#cartSubTotal").text(ui.formatCurrency(cart.subTotal));
        $("#cartDiscount").text("-" + ui.formatCurrency(cart.discountAmount));
        $("#cartShipping").text(cart.shippingAmount === 0 && items.length > 0 ? "Free" : ui.formatCurrency(cart.shippingAmount));
        $("#cartTax").text(ui.formatCurrency(cart.taxAmount));
        $("#cartGrandTotal").text(ui.formatCurrency(cart.grandTotal));
        $("#cartItemCountLabel").text(`${cart.totalItems || 0} item${cart.totalItems === 1 ? "" : "s"}`);

        if (items.length === 0) {
            $("#cartContentArea").addClass("d-none");
            $("#cartEmptyState").removeClass("d-none");
            return;
        }

        $("#cartContentArea").removeClass("d-none");
        $("#cartEmptyState").addClass("d-none");

        items.forEach(function (item) {
            const hasDiscount = item.discountPrice !== null && item.discountPrice !== undefined && item.discountPrice < item.unitPrice;
            const unitHtml = hasDiscount
                ? `<strong>${ui.formatCurrency(item.effectiveUnitPrice)}</strong><br/><small class="text-muted text-decoration-line-through">${ui.formatCurrency(item.unitPrice)}</small>`
                : `<strong>${ui.formatCurrency(item.unitPrice)}</strong>`;

            const row = `
                <tr>
                    <td>
                        <div class="d-flex align-items-center gap-3">
                            <img src="${ui.escapeHtml(item.imageUrl)}" alt="${ui.escapeHtml(item.productName)}"
                                 class="rounded-3 border" style="width: 60px; height: 48px; object-fit: cover;" />
                            <div>
                                <a href="/Shop/Details/${item.productId}" class="fw-semibold text-dark text-decoration-none">${ui.escapeHtml(item.productName)}</a>
                                <div class="small text-muted">SKU: ${ui.escapeHtml(item.sku)} &bull; ${item.availableStock} available</div>
                            </div>
                        </div>
                    </td>
                    <td>${unitHtml}</td>
                    <td style="width: 155px;">
                        <div class="input-group input-group-sm">
                            <button type="button" class="btn btn-outline-secondary js-qty-dec" data-id="${item.id}" data-qty="${item.quantity}">-</button>
                            <input type="number" class="form-control text-center js-qty-input" data-id="${item.id}" value="${item.quantity}" min="1" max="${item.availableStock}" />
                            <button type="button" class="btn btn-outline-secondary js-qty-inc" data-id="${item.id}" data-qty="${item.quantity}" data-max="${item.availableStock}">+</button>
                        </div>
                    </td>
                    <td class="fw-bold text-end">${ui.formatCurrency(item.lineTotal)}</td>
                    <td class="text-end">
                        <button type="button" class="btn btn-sm btn-outline-danger js-remove-item" data-id="${item.id}" title="Remove">
                            <i class="bi bi-trash"></i>
                        </button>
                    </td>
                </tr>`;
            $tbody.append(row);
        });

        $tbody.find(".js-qty-dec").on("click", function () {
            const id = parseInt($(this).data("id"), 10);
            const current = parseInt($(this).data("qty"), 10);
            if (current <= 1) {
                removeItem(id);
            } else {
                updateItemQuantity(id, current - 1);
            }
        });

        $tbody.find(".js-qty-inc").on("click", function () {
            const id = parseInt($(this).data("id"), 10);
            const current = parseInt($(this).data("qty"), 10);
            const max = parseInt($(this).data("max"), 10);
            if (current + 1 > max) {
                ui.showToast(`Only ${max} unit(s) available in stock.`, "warning");
                return;
            }
            updateItemQuantity(id, current + 1);
        });

        $tbody.find(".js-qty-input").on("change", function () {
            const id = parseInt($(this).data("id"), 10);
            const val = parseInt($(this).val(), 10);
            if (isNaN(val) || val < 1) {
                loadCart();
                return;
            }
            updateItemQuantity(id, val);
        });

        $tbody.find(".js-remove-item").on("click", function () {
            removeItem(parseInt($(this).data("id"), 10));
        });
    }
});
