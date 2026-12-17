$(function () {
    const API_BASE = "/api/jobs";
    const AUTO_REFRESH_MS = 3000;

    const state = {
        pageNumber: 1,
        pageSize: 10,
        search: "",
        jobType: "",
        status: "",
        sortBy: "CreatedAt",
        sortDirection: "desc",
        autoRefresh: true,
        currentJobId: null,
        jobTypes: []
    };

    const submitModalEl = document.getElementById("submitJobModal");
    const detailsModalEl = document.getElementById("jobDetailsModal");
    const submitModal = new bootstrap.Modal(submitModalEl);
    const detailsModal = new bootstrap.Modal(detailsModalEl);

    let searchDebounceTimer = null;
    let refreshTimer = null;
    let isFetching = false;

    // Initialize
    loadJobTypes();
    refreshAll(true);
    scheduleAutoRefresh();

    // Controls
    $("#openSubmitJobBtn, #emptySubmitJobBtn").on("click", openSubmitModal);

    $("#refreshJobsBtn, #retryLoadJobsBtn").on("click", function () {
        refreshAll(true);
    });

    $("#autoRefreshToggle").on("change", function () {
        state.autoRefresh = $(this).is(":checked");
        $("#liveRefreshDot").toggleClass("paused", !state.autoRefresh);
        if (state.autoRefresh) {
            refreshAll(false);
            scheduleAutoRefresh();
        } else {
            clearInterval(refreshTimer);
            refreshTimer = null;
        }
    });

    $(".job-kpi-card").on("click", function () {
        const statusVal = String($(this).data("status-filter") ?? "");
        state.status = statusVal;
        state.pageNumber = 1;
        $("#filterJobStatus").val(statusVal);
        highlightActiveKpi();
        loadJobs(true);
    });

    $("#filterJobSearch").on("input", function () {
        clearTimeout(searchDebounceTimer);
        searchDebounceTimer = setTimeout(function () {
            state.search = $("#filterJobSearch").val().trim();
            state.pageNumber = 1;
            loadJobs(true);
        }, 300);
    });

    $("#filterJobType").on("change", function () {
        state.jobType = $(this).val();
        state.pageNumber = 1;
        loadJobs(true);
    });

    $("#filterJobStatus").on("change", function () {
        state.status = $(this).val();
        state.pageNumber = 1;
        highlightActiveKpi();
        loadJobs(true);
    });

    $("#filterJobSortBy").on("change", function () {
        state.sortBy = $(this).val();
        state.pageNumber = 1;
        loadJobs(true);
    });

    $("#filterJobSortDir").on("change", function () {
        state.sortDirection = $(this).val();
        state.pageNumber = 1;
        loadJobs(true);
    });

    $("#filterJobPageSize").on("change", function () {
        state.pageSize = parseInt($(this).val(), 10) || 10;
        state.pageNumber = 1;
        loadJobs(true);
    });

    $("#resetJobFiltersBtn").on("click", function () {
        state.search = "";
        state.jobType = "";
        state.status = "";
        state.sortBy = "CreatedAt";
        state.sortDirection = "desc";
        state.pageSize = 10;
        state.pageNumber = 1;

        $("#filterJobSearch").val("");
        $("#filterJobType").val("");
        $("#filterJobStatus").val("");
        $("#filterJobSortBy").val("CreatedAt");
        $("#filterJobSortDir").val("desc");
        $("#filterJobPageSize").val("10");

        highlightActiveKpi();
        loadJobs(true);
    });

    $("#jobTypeSelect").on("change", applySelectedTypeInfo);

    $("#loadSamplePayloadBtn").on("click", function () {
        const selected = getSelectedJobTypeInfo();
        if (selected) {
            $("#jobPayloadInput").val(prettyJson(selected.samplePayload)).removeClass("is-invalid");
        }
    });

    $("#submitJobForm").on("submit", function (e) {
        e.preventDefault();
        submitJob();
    });

    $("#jobPayloadInput").on("input", function () {
        $(this).removeClass("is-invalid");
        $("#submitJobAlert").addClass("d-none");
    });

    $("#detailRetryBtn").on("click", function () {
        if (state.currentJobId) {
            retryJob(state.currentJobId, true);
        }
    });

    $("#detailCancelBtn").on("click", function () {
        if (state.currentJobId) {
            cancelJob(state.currentJobId, true);
        }
    });

    // Core Functions
    function scheduleAutoRefresh() {
        if (refreshTimer) {
            clearInterval(refreshTimer);
        }
        refreshTimer = setInterval(function () {
            if (!state.autoRefresh || document.hidden) return;
            refreshAll(false);
            if ($(detailsModalEl).hasClass("show") && state.currentJobId) {
                refreshJobDetails(state.currentJobId, false);
            }
        }, AUTO_REFRESH_MS);
    }

    function refreshAll(showSpinner) {
        loadSummary();
        loadJobs(showSpinner);
    }

    function loadJobTypes() {
        $.ajax({
            url: `${API_BASE}/types`,
            type: "GET",
            dataType: "json",
            success: function (response) {
                if (!response || !response.success || !Array.isArray(response.data)) return;
                state.jobTypes = response.data;
                populateJobTypeSelects();
            }
        });
    }

    function populateJobTypeSelects() {
        const $filterSelect = $("#filterJobType");
        const currentFilter = $filterSelect.val();
        $filterSelect.empty().append('<option value="">All Job Types</option>');

        const $submitSelect = $("#jobTypeSelect");
        $submitSelect.empty();

        state.jobTypes.forEach(function (t) {
            $filterSelect.append($("<option></option>").val(t.jobType).text(`${t.displayName} (${t.jobType})`));
            $submitSelect.append($("<option></option>").val(t.jobType).text(`${t.displayName} (${t.jobType})`));
        });

        if (currentFilter) {
            $filterSelect.val(currentFilter);
        }
        applySelectedTypeInfo();
    }

    function getSelectedJobTypeInfo() {
        const selectedType = $("#jobTypeSelect").val();
        return state.jobTypes.find(t => t.jobType === selectedType) || null;
    }

    function applySelectedTypeInfo() {
        const info = getSelectedJobTypeInfo();
        if (!info) return;
        $("#jobTypeDescription").text(info.description || "");
        $("#jobPayloadInput").val(prettyJson(info.samplePayload || "{}")).removeClass("is-invalid");
    }

    function loadSummary() {
        $.ajax({
            url: `${API_BASE}/summary`,
            type: "GET",
            dataType: "json",
            success: function (response) {
                if (!response || !response.success || !response.data) return;
                const s = response.data;
                $("#kpiTotalCount").text(s.totalCount ?? 0);
                $("#kpiPendingCount").text(s.pendingCount ?? 0);
                $("#kpiProcessingCount").text(s.processingCount ?? 0);
                $("#kpiCompletedCount").text(s.completedCount ?? 0);
                $("#kpiFailedCount").text(s.failedCount ?? 0);
                $("#kpiCancelledCount").text(s.cancelledCount ?? 0);
            }
        });
    }

    function loadJobs(showSpinner) {
        if (isFetching) return;
        isFetching = true;
        if (showSpinner) {
            $("#jobsLoadingOverlay").removeClass("d-none");
        }

        const params = {
            pageNumber: state.pageNumber,
            pageSize: state.pageSize,
            sortBy: state.sortBy,
            sortDirection: state.sortDirection
        };
        if (state.search) params.search = state.search;
        if (state.jobType) params.jobType = state.jobType;
        if (state.status !== "") params.status = state.status;

        $.ajax({
            url: API_BASE,
            type: "GET",
            data: params,
            dataType: "json",
            success: function (response) {
                hideErrorBanner();
                if (!response || !response.success || !response.data) {
                    showErrorBanner("Unexpected response payload received from /api/jobs.");
                    renderJobs({ items: [], totalCount: 0, pageNumber: 1, pageSize: state.pageSize, totalPages: 0 });
                    return;
                }
                renderJobs(response.data);
                $("#lastRefreshedText").text(new Date().toLocaleTimeString());
            },
            error: function (xhr) {
                const msg = extractErrorMessage(xhr, "Failed to load background jobs.");
                showErrorBanner(msg);
            },
            complete: function () {
                isFetching = false;
                $("#jobsLoadingOverlay").addClass("d-none");
            }
        });
    }

    function renderJobs(paged) {
        const items = paged.items || [];
        const $tbody = $("#jobsTableBody");
        $tbody.empty();

        if (items.length === 0) {
            $("#jobsTable").addClass("d-none");
            $("#jobsEmptyState").removeClass("d-none");
        } else {
            $("#jobsTable").removeClass("d-none");
            $("#jobsEmptyState").addClass("d-none");

            items.forEach(function (job) {
                const $tr = $("<tr></tr>");
                const shortCorr = job.correlationId ? (job.correlationId.length > 14 ? job.correlationId.slice(0, 14) + "…" : job.correlationId) : "-";
                const retryRatio = `${job.retryCount} / ${job.maxRetries}`;
                const timingText = job.completedAt
                    ? `Done ${formatDateTime(job.completedAt)}`
                    : (job.nextRetryAt ? `Retry ${formatDateTime(job.nextRetryAt)}` : (job.startedAt ? `Started ${formatDateTime(job.startedAt)}` : "Queued"));

                $tr.append($("<td></td>").html(`<span class="job-mono fw-semibold text-primary">#${escapeHtml(job.id)}</span>`));
                $tr.append($("<td></td>").html(`<span class="badge bg-light text-dark border">${escapeHtml(job.jobType)}</span>`));
                $tr.append($("<td></td>").html(renderStatusBadge(job.status, job.cancellationRequested)));
                $tr.append($("<td></td>").html(`<span class="badge bg-secondary-subtle text-secondary">${job.priority}</span>`));
                $tr.append($("<td></td>").text(retryRatio));
                $tr.append($("<td></td>").html(`<span class="job-mono text-muted" title="${escapeHtml(job.correlationId)}">${escapeHtml(shortCorr)}</span>`));
                $tr.append($("<td></td>").addClass("small text-muted").text(formatDateTime(job.createdAt)));
                $tr.append($("<td></td>").addClass("small text-muted").text(timingText));

                const $actions = $("<td></td>").addClass("text-end text-nowrap");
                const $viewBtn = $('<button type="button" class="btn btn-outline-primary job-action-btn me-1" title="View Details"><i class="bi bi-eye"></i></button>')
                    .on("click", function () { openDetailsModal(job.id); });
                $actions.append($viewBtn);

                if (job.status === 3) {
                    const $retryBtn = $('<button type="button" class="btn btn-outline-warning job-action-btn me-1" title="Retry Job"><i class="bi bi-arrow-repeat"></i></button>')
                        .on("click", function () { retryJob(job.id, false); });
                    $actions.append($retryBtn);
                }

                if ((job.status === 0 || job.status === 1) && !job.cancellationRequested) {
                    const $cancelBtn = $('<button type="button" class="btn btn-outline-danger job-action-btn" title="Cancel Job"><i class="bi bi-stop-circle"></i></button>')
                        .on("click", function () { cancelJob(job.id, false); });
                    $actions.append($cancelBtn);
                }

                $tr.append($actions);
                $tbody.append($tr);
            });
        }

        renderPagination(paged);
    }

    function renderPagination(paged) {
        const totalCount = paged.totalCount || 0;
        const pageNumber = paged.pageNumber || 1;
        const pageSize = paged.pageSize || state.pageSize;
        const totalPages = paged.totalPages || 0;

        if (totalCount === 0) {
            $("#jobsPaginationInfo").text("Showing 0 jobs");
        } else {
            const start = (pageNumber - 1) * pageSize + 1;
            const end = Math.min(totalCount, pageNumber * pageSize);
            $("#jobsPaginationInfo").text(`Showing ${start}–${end} of ${totalCount} jobs`);
        }

        const $ul = $("#jobsPagination").empty();
        if (totalPages <= 1) return;

        const addPageItem = (label, targetPage, disabled, active) => {
            const $li = $("<li></li>").addClass("page-item");
            if (disabled) $li.addClass("disabled");
            if (active) $li.addClass("active");
            const $a = $('<button type="button" class="page-link"></button>').text(label);
            if (!disabled && !active) {
                $a.on("click", function () {
                    state.pageNumber = targetPage;
                    loadJobs(true);
                });
            }
            $li.append($a);
            $ul.append($li);
        };

        addPageItem("Prev", pageNumber - 1, pageNumber <= 1, false);
        const startPage = Math.max(1, pageNumber - 2);
        const endPage = Math.min(totalPages, pageNumber + 2);
        for (let p = startPage; p <= endPage; p++) {
            addPageItem(String(p), p, false, p === pageNumber);
        }
        addPageItem("Next", pageNumber + 1, pageNumber >= totalPages, false);
    }

    function openSubmitModal() {
        $("#submitJobAlert").addClass("d-none").text("");
        $("#jobPriorityInput").val("10");
        $("#jobMaxRetriesInput").val("3");
        $("#jobCorrelationIdInput").val("");
        $("#jobIdempotencyKeyInput").val("");
        applySelectedTypeInfo();
        submitModal.show();
    }

    function submitJob() {
        const rawPayloadText = $("#jobPayloadInput").val().trim() || "{}";
        let parsedPayload;
        try {
            parsedPayload = JSON.parse(rawPayloadText);
            if (typeof parsedPayload !== "object" || parsedPayload === null || Array.isArray(parsedPayload)) {
                throw new Error("Payload must be a JSON object.");
            }
        } catch (err) {
            $("#jobPayloadInput").addClass("is-invalid");
            $("#jobPayloadError").text(err.message || "Invalid JSON object.");
            return;
        }

        const requestBody = {
            jobType: $("#jobTypeSelect").val(),
            payload: parsedPayload,
            priority: parseInt($("#jobPriorityInput").val(), 10) || 0,
            maxRetries: parseInt($("#jobMaxRetriesInput").val(), 10),
            correlationId: $("#jobCorrelationIdInput").val().trim() || null,
            idempotencyKey: $("#jobIdempotencyKeyInput").val().trim() || null
        };

        setSubmitLoading(true);

        $.ajax({
            url: API_BASE,
            type: "POST",
            contentType: "application/json",
            headers: getAntiforgeryHeader(),
            data: JSON.stringify(requestBody),
            dataType: "json",
            success: function (response) {
                submitModal.hide();
                showToast(response.message || "Background job submitted.", "success");
                refreshAll(true);
            },
            error: function (xhr) {
                const msg = extractErrorMessage(xhr, "Failed to submit job.");
                $("#submitJobAlert").removeClass("d-none").text(msg);
            },
            complete: function () {
                setSubmitLoading(false);
            }
        });
    }

    function openDetailsModal(jobId) {
        state.currentJobId = jobId;
        $("#jobDetailsLoading").removeClass("d-none");
        $("#jobDetailsContent").addClass("d-none");
        $("#detailRetryBtn, #detailCancelBtn").addClass("d-none");
        detailsModal.show();
        refreshJobDetails(jobId, true);
    }

    function refreshJobDetails(jobId, showErrorToast) {
        $.ajax({
            url: `${API_BASE}/${jobId}`,
            type: "GET",
            dataType: "json",
            success: function (response) {
                if (!response || !response.success || !response.data) return;
                const job = response.data;
                $("#detailJobIdSubtitle").text(`Job #${job.id}`);
                $("#detailJobTypeBadge").text(job.jobType);
                $("#detailJobStatusBadge").html(renderStatusBadge(job.status, job.cancellationRequested));
                $("#detailCancelFlagBadge").toggleClass("d-none", !(job.cancellationRequested && job.status === 1));
                $("#detailPriority").text(job.priority);
                $("#detailCorrelationId").text(job.correlationId || "-");
                $("#detailIdempotencyKey").text(job.idempotencyKey || "-");
                $("#detailRetries").text(`${job.retryCount} / ${job.maxRetries}`);
                $("#detailLockedBy").text(job.lockedBy || "-");
                $("#detailLockedUntil").text(job.lockedUntil ? formatDateTime(job.lockedUntil) : "-");
                $("#detailCreatedAt").text(formatDateTime(job.createdAt));
                $("#detailStartedAt").text(job.startedAt ? formatDateTime(job.startedAt) : "-");
                $("#detailNextRetryAt").text(job.nextRetryAt ? formatDateTime(job.nextRetryAt) : "-");
                $("#detailCompletedAt").text(job.completedAt ? formatDateTime(job.completedAt) : "-");
                $("#detailPayloadPre").text(prettyJson(job.payload));

                if (job.lastError) {
                    $("#detailErrorSection").removeClass("d-none");
                    $("#detailLastError").text(job.lastError);
                } else {
                    $("#detailErrorSection").addClass("d-none");
                    $("#detailLastError").text("");
                }

                $("#detailRetryBtn").toggleClass("d-none", job.status !== 3);
                $("#detailCancelBtn").toggleClass("d-none", !((job.status === 0 || job.status === 1) && !job.cancellationRequested));

                $("#jobDetailsLoading").addClass("d-none");
                $("#jobDetailsContent").removeClass("d-none");
            },
            error: function (xhr) {
                if (showErrorToast) {
                    detailsModal.hide();
                    showToast(extractErrorMessage(xhr, "Failed to load job details."), "danger");
                }
            }
        });
    }

    function retryJob(jobId, fromDetails) {
        $.ajax({
            url: `${API_BASE}/${jobId}/retry`,
            type: "POST",
            headers: getAntiforgeryHeader(),
            dataType: "json",
            success: function (response) {
                showToast(response.message || "Job queued for retry.", "success");
                refreshAll(false);
                if (fromDetails) {
                    refreshJobDetails(jobId, false);
                }
            },
            error: function (xhr) {
                showToast(extractErrorMessage(xhr, "Unable to retry job."), "danger");
            }
        });
    }

    function cancelJob(jobId, fromDetails) {
        $.ajax({
            url: `${API_BASE}/${jobId}/cancel`,
            type: "POST",
            headers: getAntiforgeryHeader(),
            dataType: "json",
            success: function (response) {
                showToast(response.message || "Cancellation requested.", "warning");
                refreshAll(false);
                if (fromDetails) {
                    refreshJobDetails(jobId, false);
                }
            },
            error: function (xhr) {
                showToast(extractErrorMessage(xhr, "Unable to cancel job."), "danger");
            }
        });
    }

    // Helpers
    function highlightActiveKpi() {
        $(".job-kpi-card").removeClass("active-filter");
        $(`.job-kpi-card[data-status-filter="${state.status}"]`).addClass("active-filter");
    }

    function renderStatusBadge(status, cancellationRequested) {
        switch (status) {
            case 0:
                return '<span class="badge bg-warning-subtle text-warning-emphasis border border-warning-subtle"><i class="bi bi-hourglass-split me-1"></i>Pending</span>';
            case 1:
                if (cancellationRequested) {
                    return '<span class="badge bg-warning-subtle text-warning-emphasis border border-warning-subtle"><i class="bi bi-stop-circle me-1"></i>Cancelling</span>';
                }
                return '<span class="badge bg-info-subtle text-info-emphasis border border-info-subtle"><i class="bi bi-arrow-repeat me-1"></i>Processing</span>';
            case 2:
                return '<span class="badge bg-success-subtle text-success-emphasis border border-success-subtle"><i class="bi bi-check-circle me-1"></i>Completed</span>';
            case 3:
                return '<span class="badge bg-danger-subtle text-danger-emphasis border border-danger-subtle"><i class="bi bi-x-octagon me-1"></i>Failed</span>';
            case 4:
                return '<span class="badge bg-secondary-subtle text-secondary-emphasis border border-secondary-subtle"><i class="bi bi-slash-circle me-1"></i>Cancelled</span>';
            default:
                return '<span class="badge bg-light text-dark">Unknown</span>';
        }
    }

    function setSubmitLoading(isLoading) {
        $("#submitJobBtn").prop("disabled", isLoading);
        $("#submitJobSpinner").toggleClass("d-none", !isLoading);
        $("#submitJobIcon").toggleClass("d-none", isLoading);
    }

    function showErrorBanner(msg) {
        $("#jobsErrorBannerMessage").text(msg);
        $("#jobsErrorBanner").removeClass("d-none").addClass("d-flex");
    }

    function hideErrorBanner() {
        $("#jobsErrorBanner").addClass("d-none").removeClass("d-flex");
    }

    function getAntiforgeryHeader() {
        const token = $('input[name="__RequestVerificationToken"]').first().val();
        return token ? { "RequestVerificationToken": token } : {};
    }

    function extractErrorMessage(xhr, fallback) {
        try {
            const body = xhr.responseJSON || (xhr.responseText ? JSON.parse(xhr.responseText) : null);
            if (body) {
                if (Array.isArray(body.errors) && body.errors.length > 0) {
                    return body.errors.join(" ");
                }
                if (body.message) return body.message;
            }
        } catch (_) {
        }
        if (xhr.status === 401) return "Session expired. Please sign in again.";
        return fallback;
    }

    function prettyJson(raw) {
        try {
            const parsed = typeof raw === "string" ? JSON.parse(raw) : raw;
            return JSON.stringify(parsed, null, 2);
        } catch (_) {
            return raw || "{}";
        }
    }

    function formatDateTime(iso) {
        if (!iso) return "-";
        const d = new Date(iso);
        return Number.isNaN(d.getTime()) ? String(iso) : d.toLocaleString();
    }

    function escapeHtml(text) {
        return String(text ?? "")
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#39;");
    }

    function showToast(message, variant) {
        const bgClass = variant === "danger" ? "text-bg-danger"
            : variant === "warning" ? "text-bg-warning"
            : "text-bg-success";

        const $toast = $(`
            <div class="toast align-items-center ${bgClass} border-0 shadow" role="alert" aria-live="assertive" aria-atomic="true">
                <div class="d-flex">
                    <div class="toast-body small fw-semibold"></div>
                    <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Close"></button>
                </div>
            </div>`);
        $toast.find(".toast-body").text(message);
        $("#jobsToastContainer").append($toast);
        const bsToast = new bootstrap.Toast($toast[0], { delay: 4000 });
        $toast.on("hidden.bs.toast", function () { $toast.remove(); });
        bsToast.show();
    }
});
