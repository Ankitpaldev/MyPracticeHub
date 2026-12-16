$(function () {
    const ui = window.EcommerceUI;
    const isShopIndex = $("#shopProductsGrid").length > 0;

    const state = {
        search: $("#shopSearch").val() || "",
        categoryId: $("#shopCategory").val() || "",
        minPrice: $("#shopMinPrice").val() || "",
        maxPrice: $("#shopMaxPrice").val() || "",
        inStockOnly: $("#shopInStockOnly").is(":checked"),
        sortBy: $("#shopSortBy").val() || "CreatedDate",
        sortDirection: $("#shopSortDir").val() || "desc",
        pageNumber: 1,
        pageSize: 8
    };

    let debounceTimer = null;

    if (isShopIndex) {
        $("#shopSearch").on("input", function () {
            clearTimeout(debounceTimer);
            debounceTimer = setTimeout(function () {
                state.search = $("#shopSearch").val().trim();
                state.pageNumber = 1;
                loadProducts();
            }, 300);
        });

        $("#shopCategory, #shopSortBy, #shopSortDir, #shopInStockOnly").on("change", function () {
            state.categoryId = $("#shopCategory").val();
            state.sortBy = $("#shopSortBy").val();
            state.sortDirection = $("#shopSortDir").val();
            state.inStockOnly = $("#shopInStockOnly").is(":checked");
            state.pageNumber = 1;
            loadProducts();
        });

        $("#shopApplyPriceBtn").on("click", function () {
            state.minPrice = $("#shopMinPrice").val();
            state.maxPrice = $("#shopMaxPrice").val();
            state.pageNumber = 1;
            loadProducts();
        });

        $("#shopResetBtn").on("click", function () {
            state.search = "";
            state.categoryId = "";
            state.minPrice = "";
            state.maxPrice = "";
            state.inStockOnly = false;
            state.sortBy = "CreatedDate";
            state.sortDirection = "desc";
            state.pageNumber = 1;

            $("#shopSearch").val("");
            $("#shopCategory").val("");
            $("#shopMinPrice").val("");
            $("#shopMaxPrice").val("");
            $("#shopInStockOnly").prop("checked", false);
            $("#shopSortBy").val("CreatedDate");
            $("#shopSortDir").val("desc");

            $(".js-category-chip").removeClass("btn-primary").addClass("btn-outline-secondary");
            $(".js-category-chip[data-category-id='']").removeClass("btn-outline-secondary").addClass("btn-primary");

            loadProducts();
        });

        $(".js-category-chip").on("click", function () {
            const catId = $(this).data("category-id") || "";
            $(".js-category-chip").removeClass("btn-primary").addClass("btn-outline-secondary");
            $(this).removeClass("btn-outline-secondary").addClass("btn-primary");
            $("#shopCategory").val(catId);
            state.categoryId = catId;
            state.pageNumber = 1;
            loadProducts();
        });

        // Initial binding for server-rendered cards
        bindAddToCartButtons($(document));
    } else {
        // Product Details page Add to Cart
        bindAddToCartButtons($(document));
    }

    function loadProducts() {
        $("#shopLoadingOverlay").removeClass("d-none");

        const query = {
            pageNumber: state.pageNumber,
            pageSize: state.pageSize,
            sortBy: state.sortBy,
            sortDirection: state.sortDirection,
            inStockOnly: state.inStockOnly
        };
        if (state.search) query.search = state.search;
        if (state.categoryId) query.categoryId = state.categoryId;
        if (state.minPrice) query.minPrice = state.minPrice;
        if (state.maxPrice) query.maxPrice = state.maxPrice;

        $.ajax({
            url: "/api/products",
            type: "GET",
            data: query,
            dataType: "json",
            success: function (res) {
                if (!res || !res.success || !res.data) {
                    ui.showToast("Failed to load products.", "danger");
                    return;
                }
                renderProducts(res.data);
            },
            error: function (xhr) {
                ui.handleAjaxError(xhr, "Unable to load products.");
            },
            complete: function () {
                $("#shopLoadingOverlay").addClass("d-none");
            }
        });
    }

    function renderProducts(paged) {
        const $grid = $("#shopProductsGrid");
        const items = paged.items || [];
        $grid.empty();

        if (items.length === 0) {
            $("#shopEmptyState").removeClass("d-none");
            $("#shopPagination").empty();
            $("#shopCountLabel").text("0 products");
            return;
        }

        $("#shopEmptyState").addClass("d-none");
        $("#shopCountLabel").text(`${paged.totalCount} product${paged.totalCount === 1 ? "" : "s"}`);

        items.forEach(function (p) {
            const hasDiscount = p.discountPrice !== null && p.discountPrice !== undefined && p.discountPrice < p.price;
            const stockBadge = p.stockQuantity > 0
                ? `<span class="badge bg-success-subtle text-success">${p.stockQuantity} in stock</span>`
                : `<span class="badge bg-danger-subtle text-danger">Out of stock</span>`;

            const priceHtml = hasDiscount
                ? `<span class="fs-5 fw-bold text-primary">${ui.formatCurrency(p.discountPrice)}</span>
                   <small class="text-muted text-decoration-line-through ms-1">${ui.formatCurrency(p.price)}</small>`
                : `<span class="fs-5 fw-bold text-dark">${ui.formatCurrency(p.price)}</span>`;

            const discountPill = hasDiscount
                ? `<span class="badge bg-danger shop-discount-badge">-${p.discountPercentage}%</span>`
                : "";

            const html = `
                <div class="col-sm-6 col-lg-4 col-xl-3">
                    <div class="hub-card shop-product-card h-100 d-flex flex-column">
                        <a href="/Shop/Details/${p.productId}" class="shop-product-img-wrap text-decoration-none">
                            <img src="${ui.escapeHtml(p.imageUrl)}" alt="${ui.escapeHtml(p.productName)}" class="shop-product-img" />
                            ${discountPill}
                        </a>
                        <div class="p-3 d-flex flex-column flex-grow-1">
                            <div class="d-flex justify-content-between align-items-center mb-1">
                                <small class="text-primary fw-semibold">${ui.escapeHtml(p.categoryName)}</small>
                                ${stockBadge}
                            </div>
                            <h6 class="fw-bold mb-1">
                                <a href="/Shop/Details/${p.productId}" class="text-dark text-decoration-none">${ui.escapeHtml(p.productName)}</a>
                            </h6>
                            <p class="text-muted small mb-3 flex-grow-1">${ui.escapeHtml(p.description.length > 85 ? p.description.substring(0, 85) + "..." : p.description)}</p>
                            <div class="d-flex justify-content-between align-items-center pt-2 border-top">
                                <div>${priceHtml}</div>
                                <button type="button" class="btn btn-primary btn-sm js-add-to-cart"
                                        data-product-id="${p.productId}" ${p.stockQuantity <= 0 ? "disabled" : ""}>
                                    <i class="bi bi-cart-plus me-1"></i>Add
                                </button>
                            </div>
                        </div>
                    </div>
                </div>`;
            $grid.append(html);
        });

        bindAddToCartButtons($grid);
        renderPagination(paged);
    }

    function renderPagination(paged) {
        const $ul = $("#shopPagination");
        $ul.empty();
        if (paged.totalPages <= 1) return;

        $ul.append(`<li class="page-item ${paged.hasPreviousPage ? "" : "disabled"}"><button type="button" class="page-link" data-page="${paged.pageNumber - 1}">Previous</button></li>`);
        for (let i = 1; i <= paged.totalPages; i++) {
            $ul.append(`<li class="page-item ${i === paged.pageNumber ? "active" : ""}"><button type="button" class="page-link" data-page="${i}">${i}</button></li>`);
        }
        $ul.append(`<li class="page-item ${paged.hasNextPage ? "" : "disabled"}"><button type="button" class="page-link" data-page="${paged.pageNumber + 1}">Next</button></li>`);

        $ul.find("button.page-link").on("click", function () {
            const page = parseInt($(this).data("page"), 10);
            if (!isNaN(page) && page >= 1 && page <= paged.totalPages && page !== state.pageNumber) {
                state.pageNumber = page;
                loadProducts();
            }
        });
    }

    function bindAddToCartButtons($scope) {
        $scope.find(".js-add-to-cart").off("click").on("click", function () {
            const $btn = $(this);
            const productId = parseInt($btn.data("product-id"), 10);
            const qtyInputId = $btn.data("qty-input");
            const quantity = qtyInputId ? (parseInt($(qtyInputId).val(), 10) || 1) : 1;

            $btn.prop("disabled", true);
            $.ajax({
                url: "/api/cart/items",
                type: "POST",
                contentType: "application/json",
                headers: ui.getAntiforgeryHeader(),
                data: JSON.stringify({ productId, quantity }),
                dataType: "json",
                success: function (res) {
                    if (res && res.success && res.data) {
                        ui.updateCartBadge(res.data.totalItems);
                        ui.showToast("Added to shopping cart.", "success");
                    }
                },
                error: function (xhr) {
                    ui.handleAjaxError(xhr, "Could not add item to cart.");
                },
                complete: function () {
                    $btn.prop("disabled", false);
                }
            });
        });
    }
});
