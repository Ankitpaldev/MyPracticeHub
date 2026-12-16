$(function () {
    const $sidebar = $("#appSidebar");
    const $backdrop = $("#sidebarBackdrop");

    function closeSidebar() {
        $sidebar.removeClass("open");
        $backdrop.removeClass("show");
    }

    $("#openSidebarBtn").on("click", function () {
        $sidebar.addClass("open");
        $backdrop.addClass("show");
    });

    $("#closeSidebarBtn, #sidebarBackdrop").on("click", closeSidebar);

    // Auto-sync progress input when status changes on Create/Edit project forms
    $("#Status").on("change", function () {
        const val = $(this).val();
        const $progress = $("#ProgressPercentage");
        if (!$progress.length) return;

        if (val === "3" || val === "Completed") {
            $progress.val(100);
        } else if (val === "1" || val === "NotStarted") {
            $progress.val(0);
        } else if (parseInt($progress.val(), 10) === 0 || parseInt($progress.val(), 10) === 100) {
            $progress.val(25);
        }
    });

    // Quick AJAX status update on project details page
    $(".js-quick-status").on("click", function () {
        const $btn = $(this);
        const projectId = $btn.data("project-id");
        const statusValue = $btn.data("status");
        const progressValue = $btn.data("progress");
        const token = $('input[name="__RequestVerificationToken"]').first().val();

        $.ajax({
            url: `/Projects/UpdateStatus/${projectId}`,
            type: "POST",
            data: {
                __RequestVerificationToken: token,
                Status: statusValue,
                ProgressPercentage: progressValue
            },
            success: function () {
                window.location.reload();
            },
            error: function () {
                alert("Unable to update project status. Please try again.");
            }
        });
    });
});
