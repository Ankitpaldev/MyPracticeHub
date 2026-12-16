$(function () {

    const API_BASE = "/api/EmployeeManagementSystem";
    const state = {
        pageNumber: 1,
        pageSize: 10,
        search: "",
        department: "",
        status: "",
        sortBy: "Id",
        sortDirection: "desc",
        currentEmployeeId: null
    };

    const formModalEl = document.getElementById("employeeFormModal");
    const detailsModalEl = document.getElementById("employeeDetailsModal");
    const deleteModalEl = document.getElementById("deleteEmployeeModal");

    const formModal = new bootstrap.Modal(formModalEl);
    const detailsModal = new bootstrap.Modal(detailsModalEl);
    const deleteModal = new bootstrap.Modal(deleteModalEl);

    let searchDebounceTimer = null;

    // ---------------------------------------------------------
    // Initialization & Event Bindings
    // ---------------------------------------------------------
    loadSummary();
    loadEmployees();

    $("#addEmployeeBtn, #emptyAddEmployeeBtn").on("click", function () {
        openCreateModal();
    });

    $("#refreshEmployeesBtn").on("click", function () {
        loadSummary();
        loadEmployees();
    });

    $("#filterSearch").on("input", function () {
        clearTimeout(searchDebounceTimer);
        searchDebounceTimer = setTimeout(function () {
            state.search = $("#filterSearch").val().trim();
            state.pageNumber = 1;
            loadEmployees();
        }, 300);
    });

    $("#filterDepartment").on("change", function () {
        state.department = $(this).val();
        state.pageNumber = 1;
        loadEmployees();
    });

    $("#filterStatus").on("change", function () {
        state.status = $(this).val();
        state.pageNumber = 1;
        loadEmployees();
    });

    $("#filterSortBy").on("change", function () {
        state.sortBy = $(this).val();
        state.pageNumber = 1;
        loadEmployees();
    });

    $("#filterSortDir").on("change", function () {
        state.sortDirection = $(this).val();
        state.pageNumber = 1;
        loadEmployees();
    });

    $("#filterPageSize").on("change", function () {
        state.pageSize = parseInt($(this).val(), 10) || 10;
        state.pageNumber = 1;
        loadEmployees();
    });

    $("#resetFiltersBtn").on("click", function () {
        state.search = "";
        state.department = "";
        state.status = "";
        state.sortBy = "Id";
        state.sortDirection = "desc";
        state.pageSize = 10;
        state.pageNumber = 1;

        $("#filterSearch").val("");
        $("#filterDepartment").val("");
        $("#filterStatus").val("");
        $("#filterSortBy").val("Id");
        $("#filterSortDir").val("desc");
        $("#filterPageSize").val("10");

        loadEmployees();
    });

    $("#employeeForm").on("submit", function (e) {
        e.preventDefault();
        saveEmployee();
    });

    $("#detailsEditBtn").on("click", function () {
        const id = state.currentEmployeeId;
        detailsModal.hide();
        if (id) {
            openEditModal(id);
        }
    });

    $("#confirmDeleteEmployeeBtn").on("click", function () {
        const id = parseInt($("#deleteEmployeeId").val(), 10);
        if (id) {
            deleteEmployee(id);
        }
    });

    // Clear invalid styling as user corrects inputs
    $("#employeeForm input, #employeeForm select").on("input change", function () {
        $(this).removeClass("is-invalid");
    });

    // ---------------------------------------------------------
    // Core Reusable AJAX Functions
    // ---------------------------------------------------------
    function loadEmployees() {
        setTableLoading(true);

        const queryParams = {
            pageNumber: state.pageNumber,
            pageSize: state.pageSize,
            sortBy: state.sortBy,
            sortDirection: state.sortDirection
        };
        if (state.search) queryParams.search = state.search;
        if (state.department) queryParams.department = state.department;
        if (state.status) queryParams.status = state.status;

        $.ajax({
            url: API_BASE,
            type: "GET",
            data: queryParams,
            dataType: "json",
            success: function (response) {
                if (!response || !response.success || !response.data) {
                    showToast("Received an unexpected empty response while loading employees.", "danger");
                    renderEmployees({ items: [], totalCount: 0, pageNumber: 1, pageSize: state.pageSize, totalPages: 0 });
                    return;
                }
                renderEmployees(response.data);
            },
            error: function (xhr) {
                handleAjaxError(xhr, "Unable to load employees.");
            },
            complete: function () {
                setTableLoading(false);
            }
        });
    }

    function loadSummary() {
        $.ajax({
            url: `${API_BASE}/summary`,
            type: "GET",
            dataType: "json",
            success: function (response) {
                if (!response || !response.success || !response.data) return;
                const s = response.data;
                $("#empTotalCount").text(s.totalCount ?? 0);
                $("#empActiveCount").text(s.activeCount ?? 0);
                $("#empOnLeaveCount").text(s.onLeaveCount ?? 0);
                $("#empInactiveCount").text(s.inactiveCount ?? 0);

                populateDepartments(s.departments || []);
            },
            error: function (xhr) {
                if (xhr.status === 401) {
                    handleAjaxError(xhr, "Session expired.");
                }
            }
        });
    }

    function loadEmployeeById(id) {
        return $.ajax({
            url: `${API_BASE}/${id}`,
            type: "GET",
            dataType: "json"
        });
    }

    function openCreateModal() {
        resetEmployeeForm();
        $("#employeeFormModalLabel").text("Add Employee");
        $("#employeeFormSubtitle").text("Create a new employee record");
        $("#saveEmployeeBtnText").text("Create Employee");
        $("#empJoiningDate").val(new Date().toISOString().split("T")[0]);
        $("#empStatus").val("1");
        formModal.show();
    }

    function openEditModal(id) {
        resetEmployeeForm();
        $("#employeeFormModalLabel").text("Edit Employee");
        $("#employeeFormSubtitle").text(`Updating Employee #${id}`);
        $("#saveEmployeeBtnText").text("Update Employee");

        loadEmployeeById(id)
            .done(function (response) {
                if (!response || !response.success || !response.data) {
                    showToast("Employee details could not be loaded.", "danger");
                    return;
                }
                const emp = response.data;
                $("#empId").val(emp.id);
                $("#empFullName").val(emp.fullName);
                $("#empEmail").val(emp.email);
                $("#empPhoneNumber").val(emp.phoneNumber);
                $("#empDepartment").val(emp.department);
                $("#empDesignation").val(emp.designation);
                $("#empSalary").val(emp.salary);
                $("#empJoiningDate").val(formatDateInput(emp.joiningDate));
                $("#empStatus").val(String(emp.status));
                formModal.show();
            })
            .fail(function (xhr) {
                handleAjaxError(xhr, "Failed to load employee for editing.");
            });
    }

    function viewEmployee(id) {
        state.currentEmployeeId = id;
        $("#detailsLoading").removeClass("d-none");
        $("#detailsContent").addClass("d-none");
        detailsModal.show();

        loadEmployeeById(id)
            .done(function (response) {
                if (!response || !response.success || !response.data) {
                    showToast("Employee details could not be loaded.", "danger");
                    detailsModal.hide();
                    return;
                }
                const emp = response.data;
                $("#detailAvatar").text(getInitials(emp.fullName));
                $("#employeeDetailsModalLabel").text(emp.fullName);
                $("#detailDesignation").text(`${emp.designation} • ${emp.department}`);
                $("#detailId").text(`#${emp.id}`);
                $("#detailFullName").text(emp.fullName);
                $("#detailEmail").text(emp.email);
                $("#detailPhone").text(emp.phoneNumber);
                $("#detailDepartment").text(emp.department);
                $("#detailSalary").text(formatCurrency(emp.salary));
                $("#detailJoiningDate").text(formatDisplayDate(emp.joiningDate));
                $("#detailCreatedAt").text(formatDisplayDateTime(emp.createdAt));
                $("#detailUpdatedAt").text(formatDisplayDateTime(emp.updatedAt));
                $("#detailStatusBadge").html(renderStatusBadge(emp.status, emp.statusLabel));

                $("#detailsLoading").addClass("d-none");
                $("#detailsContent").removeClass("d-none");
            })
            .fail(function (xhr) {
                detailsModal.hide();
                handleAjaxError(xhr, "Failed to load employee details.");
            });
    }

    function saveEmployee() {
        if (!validateEmployeeForm()) {
            return;
        }

        const empId = $("#empId").val();
        const isEdit = Boolean(empId);
        const payload = {
            fullName: $("#empFullName").val().trim(),
            email: $("#empEmail").val().trim(),
            phoneNumber: $("#empPhoneNumber").val().trim(),
            department: $("#empDepartment").val().trim(),
            designation: $("#empDesignation").val().trim(),
            salary: parseFloat($("#empSalary").val()),
            joiningDate: $("#empJoiningDate").val(),
            status: parseInt($("#empStatus").val(), 10)
        };

        setSaveLoading(true);

        $.ajax({
            url: isEdit ? `${API_BASE}/${empId}` : API_BASE,
            type: isEdit ? "PUT" : "POST",
            contentType: "application/json",
            headers: getAntiforgeryHeader(),
            data: JSON.stringify(payload),
            dataType: "json",
            success: function (response) {
                if (!response || !response.success) {
                    showFormAlert(response?.message || "Could not save employee.");
                    return;
                }
                formModal.hide();
                showToast(response.message || (isEdit ? "Employee updated successfully." : "Employee created successfully."), "success");
                loadSummary();
                loadEmployees();
            },
            error: function (xhr) {
                if (xhr.status === 400 || xhr.status === 409) {
                    const msg = extractApiErrorMessages(xhr);
                    showFormAlert(msg);
                } else {
                    handleAjaxError(xhr, "Failed to save employee record.");
                }
            },
            complete: function () {
                setSaveLoading(false);
            }
        });
    }

    function openDeleteModal(id, name) {
        $("#deleteEmployeeId").val(id);
        $("#deleteEmployeeName").text(name);
        deleteModal.show();
    }

    function deleteEmployee(id) {
        setDeleteLoading(true);

        $.ajax({
            url: `${API_BASE}/${id}`,
            type: "DELETE",
            headers: getAntiforgeryHeader(),
            dataType: "json",
            success: function (response) {
                deleteModal.hide();
                $(`#emp-row-${id}`).fadeOut(200, function () {
                    $(this).remove();
                    if ($("#employeeTableBody tr").length === 0 && state.pageNumber > 1) {
                        state.pageNumber -= 1;
                    }
                    loadSummary();
                    loadEmployees();
                });
                showToast(response?.message || "Employee deleted successfully.", "success");
            },
            error: function (xhr) {
                deleteModal.hide();
                handleAjaxError(xhr, "Failed to delete employee.");
            },
            complete: function () {
                setDeleteLoading(false);
            }
        });
    }

    function resetEmployeeForm() {
        const form = document.getElementById("employeeForm");
        if (form) form.reset();
        $("#empId").val("");
        $("#employeeFormAlert").addClass("d-none").text("");
        $("#employeeForm .is-invalid").removeClass("is-invalid");
        $("#employeeForm .invalid-feedback").text("");
    }

    function validateEmployeeForm() {
        $("#employeeFormAlert").addClass("d-none").text("");
        $("#employeeForm .is-invalid").removeClass("is-invalid");

        let isValid = true;
        const fullName = $("#empFullName").val().trim();
        const email = $("#empEmail").val().trim();
        const phone = $("#empPhoneNumber").val().trim();
        const department = $("#empDepartment").val().trim();
        const designation = $("#empDesignation").val().trim();
        const salaryRaw = $("#empSalary").val();
        const salary = parseFloat(salaryRaw);
        const joiningDate = $("#empJoiningDate").val();
        const status = $("#empStatus").val();

        if (fullName.length < 2 || fullName.length > 120) {
            setFieldError("#empFullName", "#errFullName", "Full name must be between 2 and 120 characters.");
            isValid = false;
        }

        const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
        if (!email || !emailRegex.test(email)) {
            setFieldError("#empEmail", "#errEmail", "Please enter a valid email address.");
            isValid = false;
        }

        const phoneRegex = /^\+?[0-9\s\-\(\)]{7,20}$/;
        if (!phone || !phoneRegex.test(phone)) {
            setFieldError("#empPhoneNumber", "#errPhoneNumber", "Please enter a valid phone number (7-20 digits/characters).");
            isValid = false;
        }

        if (!department) {
            setFieldError("#empDepartment", "#errDepartment", "Department is required.");
            isValid = false;
        }

        if (!designation) {
            setFieldError("#empDesignation", "#errDesignation", "Designation is required.");
            isValid = false;
        }

        if (salaryRaw === "" || isNaN(salary) || salary < 0 || salary > 10000000) {
            setFieldError("#empSalary", "#errSalary", "Salary must be between 0 and 10,000,000.");
            isValid = false;
        }

        if (!joiningDate) {
            setFieldError("#empJoiningDate", "#errJoiningDate", "Joining date is required.");
            isValid = false;
        }

        if (!status) {
            setFieldError("#empStatus", "#errStatus", "Please select a status.");
            isValid = false;
        }

        return isValid;
    }

    // ---------------------------------------------------------
    // Rendering Helpers
    // ---------------------------------------------------------
    function renderEmployees(paged) {
        const $tbody = $("#employeeTableBody");
        const items = paged.items || [];
        $tbody.empty();

        if (items.length === 0) {
            $("#employeeTable").addClass("d-none");
            $("#employeeEmptyState").removeClass("d-none");
            $("#paginationInfo").text("Showing 0 employees");
            $("#employeePagination").empty();
            return;
        }

        $("#employeeTable").removeClass("d-none");
        $("#employeeEmptyState").addClass("d-none");

        items.forEach(function (emp) {
            const rowHtml = `
                <tr id="emp-row-${emp.id}">
                    <td class="text-muted fw-semibold">#${emp.id}</td>
                    <td>
                        <div class="d-flex align-items-center gap-2">
                            <span class="emp-avatar">${escapeHtml(getInitials(emp.fullName))}</span>
                            <div>
                                <div class="fw-semibold text-dark">${escapeHtml(emp.fullName)}</div>
                                <small class="text-muted">${escapeHtml(emp.email)}</small>
                            </div>
                        </div>
                    </td>
                    <td class="text-nowrap">${escapeHtml(emp.phoneNumber)}</td>
                    <td><span class="badge bg-light text-dark border">${escapeHtml(emp.department)}</span></td>
                    <td>${escapeHtml(emp.designation)}</td>
                    <td class="fw-semibold text-nowrap">${formatCurrency(emp.salary)}</td>
                    <td class="text-nowrap small text-muted">${formatDisplayDate(emp.joiningDate)}</td>
                    <td>${renderStatusBadge(emp.status, emp.statusLabel)}</td>
                    <td class="text-end text-nowrap">
                        <div class="btn-group btn-group-sm" role="group" aria-label="Employee actions">
                            <button type="button" class="btn btn-outline-info emp-action-btn js-view-emp" data-id="${emp.id}" title="View Details">
                                <i class="bi bi-eye"></i>
                            </button>
                            <button type="button" class="btn btn-outline-primary emp-action-btn js-edit-emp" data-id="${emp.id}" title="Edit">
                                <i class="bi bi-pencil"></i>
                            </button>
                            <button type="button" class="btn btn-outline-danger emp-action-btn js-delete-emp" data-id="${emp.id}" data-name="${escapeHtml(emp.fullName)}" title="Delete">
                                <i class="bi bi-trash"></i>
                            </button>
                        </div>
                    </td>
                </tr>`;
            $tbody.append(rowHtml);
        });

        // Delegate row action buttons
        $tbody.find(".js-view-emp").on("click", function () {
            viewEmployee(parseInt($(this).data("id"), 10));
        });
        $tbody.find(".js-edit-emp").on("click", function () {
            openEditModal(parseInt($(this).data("id"), 10));
        });
        $tbody.find(".js-delete-emp").on("click", function () {
            openDeleteModal(parseInt($(this).data("id"), 10), $(this).data("name"));
        });

        renderPagination(paged);
    }

    function renderPagination(paged) {
        const total = paged.totalCount || 0;
        const page = paged.pageNumber || 1;
        const size = paged.pageSize || 10;
        const totalPages = paged.totalPages || 1;

        const start = total === 0 ? 0 : (page - 1) * size + 1;
        const end = Math.min(page * size, total);
        $("#paginationInfo").text(`Showing ${start}-${end} of ${total} employees`);

        const $ul = $("#employeePagination");
        $ul.empty();

        if (totalPages <= 1) return;

        $ul.append(`
            <li class="page-item ${paged.hasPreviousPage ? "" : "disabled"}">
                <button type="button" class="page-link" data-page="${page - 1}">Previous</button>
            </li>`);

        for (let i = 1; i <= totalPages; i++) {
            $ul.append(`
                <li class="page-item ${i === page ? "active" : ""}">
                    <button type="button" class="page-link" data-page="${i}">${i}</button>
                </li>`);
        }

        $ul.append(`
            <li class="page-item ${paged.hasNextPage ? "" : "disabled"}">
                <button type="button" class="page-link" data-page="${page + 1}">Next</button>
            </li>`);

        $ul.find("button.page-link").on("click", function () {
            const target = parseInt($(this).data("page"), 10);
            if (!isNaN(target) && target >= 1 && target <= totalPages && target !== state.pageNumber) {
                state.pageNumber = target;
                loadEmployees();
            }
        });
    }

    function populateDepartments(departments) {
        const $select = $("#filterDepartment");
        const current = state.department;
        $select.find("option:not(:first)").remove();
        departments.forEach(function (dept) {
            const selected = dept === current ? "selected" : "";
            $select.append(`<option value="${escapeHtml(dept)}" ${selected}>${escapeHtml(dept)}</option>`);
        });
    }

    // ---------------------------------------------------------
    // UI State, Validation & Error Utilities
    // ---------------------------------------------------------
    function setFieldError(inputSelector, errSelector, message) {
        $(inputSelector).addClass("is-invalid");
        $(errSelector).text(message);
    }

    function showFormAlert(message) {
        $("#employeeFormAlert").removeClass("d-none").html(message);
    }

    function setTableLoading(isLoading) {
        if (isLoading) {
            $("#tableLoadingOverlay").removeClass("d-none");
        } else {
            $("#tableLoadingOverlay").addClass("d-none");
        }
    }

    function setSaveLoading(isSaving) {
        $("#saveEmployeeBtn").prop("disabled", isSaving);
        if (isSaving) {
            $("#saveEmployeeSpinner").removeClass("d-none");
            $("#saveEmployeeIcon").addClass("d-none");
        } else {
            $("#saveEmployeeSpinner").addClass("d-none");
            $("#saveEmployeeIcon").removeClass("d-none");
        }
    }

    function setDeleteLoading(isDeleting) {
        $("#confirmDeleteEmployeeBtn").prop("disabled", isDeleting);
        if (isDeleting) {
            $("#deleteEmployeeSpinner").removeClass("d-none");
            $("#deleteEmployeeIcon").addClass("d-none");
        } else {
            $("#deleteEmployeeSpinner").addClass("d-none");
            $("#deleteEmployeeIcon").removeClass("d-none");
        }
    }

    function getAntiforgeryHeader() {
        const token = $('input[name="__RequestVerificationToken"]').first().val();
        return token ? { RequestVerificationToken: token } : {};
    }

    function extractApiErrorMessages(xhr) {
        const json = xhr.responseJSON;
        if (json) {
            if (Array.isArray(json.errors) && json.errors.length > 0) {
                return json.errors.map(escapeHtml).join("<br/>");
            }
            if (json.message) {
                return escapeHtml(json.message);
            }
        }
        return "Validation failed. Please review your entries.";
    }

    function handleAjaxError(xhr, fallbackMessage) {
        if (xhr.status === 0) {
            showToast("Network error. Please check your connection and try again.", "danger");
            return;
        }
        if (xhr.status === 401) {
            showToast("Your session has expired. Redirecting to sign in...", "warning");
            setTimeout(function () {
                window.location.href = "/Account/Login?ReturnUrl=" + encodeURIComponent(window.location.pathname);
            }, 1200);
            return;
        }
        if (xhr.status === 403) {
            showToast("You do not have permission to perform this action.", "danger");
            return;
        }
        if (xhr.status === 404) {
            showToast(xhr.responseJSON?.message || "The requested employee record was not found.", "warning");
            return;
        }
        if (xhr.status === 400 || xhr.status === 409) {
            showToast(xhr.responseJSON?.message || fallbackMessage, "danger");
            return;
        }
        if (xhr.status >= 500) {
            showToast("A server error occurred while processing your request. Please try again.", "danger");
            return;
        }
        showToast(fallbackMessage, "danger");
    }

    function showToast(message, type) {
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

        const toastHtml = `
            <div class="toast align-items-center ${bgClass} border-0 shadow" role="alert" aria-live="assertive" aria-atomic="true">
                <div class="d-flex">
                    <div class="toast-body d-flex align-items-center gap-2">
                        <i class="bi ${icon}"></i>
                        <span>${escapeHtml(message)}</span>
                    </div>
                    <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Close"></button>
                </div>
            </div>`;

        const $toast = $(toastHtml);
        $("#employeeToastContainer").append($toast);
        const toast = new bootstrap.Toast($toast[0], { delay: 3500 });
        toast.show();
        $toast.on("hidden.bs.toast", function () {
            $(this).remove();
        });
    }

    function renderStatusBadge(status, label) {
        const text = escapeHtml(label || (status === 1 ? "Active" : status === 2 ? "On Leave" : "Inactive"));
        const cls = status === 1
            ? "bg-success-subtle text-success"
            : status === 2
                ? "bg-warning-subtle text-warning"
                : "bg-secondary-subtle text-secondary";
        return `<span class="badge ${cls}">${text}</span>`;
    }

    function formatCurrency(val) {
        const num = Number(val);
        if (isNaN(num)) return "$0.00";
        return new Intl.NumberFormat("en-US", { style: "currency", currency: "USD" }).format(num);
    }

    function formatDateInput(isoStr) {
        if (!isoStr) return "";
        return String(isoStr).substring(0, 10);
    }

    function formatDisplayDate(isoStr) {
        if (!isoStr) return "-";
        const d = new Date(isoStr);
        if (isNaN(d.getTime())) return "-";
        return d.toLocaleDateString("en-US", { year: "numeric", month: "short", day: "numeric" });
    }

    function formatDisplayDateTime(isoStr) {
        if (!isoStr) return "-";
        const d = new Date(isoStr);
        if (isNaN(d.getTime())) return "-";
        return d.toLocaleString("en-US", { year: "numeric", month: "short", day: "numeric", hour: "2-digit", minute: "2-digit" });
    }

    function getInitials(name) {
        if (!name) return "?";
        const parts = String(name).trim().split(/\s+/);
        if (parts.length === 1) return parts[0].substring(0, 2).toUpperCase();
        return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase();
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
});
