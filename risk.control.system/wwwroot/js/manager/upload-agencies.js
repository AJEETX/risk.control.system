$(document).ready(function () {

    $("#agency-upload-button").prop("disabled", true);

    // Enable button only when a file is selected
    $("#postedFile").on("change", function () {
        if ($(this).val()) {
            $("#agency-upload-button").prop("disabled", false);
        } else {
            $("#agency-upload-button").prop("disabled", true);
        }
    });
    var askConfirmation = true;
    var form = document.getElementById("agency-upload-form");

    if (!form) {
        return;
    }

    $(form).on("submit", function (e) {
        if (!askConfirmation) {
            return;
        }

        e.preventDefault();
        $.confirm({
            title: "Confirm Upload Agencies",
            content: "Are you sure to upload?",
            icon: 'fas fa-building',
            type: 'blue',
            closeIcon: true,
            buttons: {
                confirm: {
                    text: "Upload",
                    btnClass: 'btn-info',
                    action: function () {
                        askConfirmation = false;
                        $("body").addClass("submit-progress-bg");
                        $(".submit-progress").removeClass("hidden");
                        $("#agency-upload-button")
                            .prop("disabled", true)
                            .html("<i class='fas fa-sync fa-spin' aria-hidden='true'></i> Upload");

                        setTimeout(function () {
                            HTMLFormElement.prototype.submit.call(form);
                        }, 50);
                    }
                },
                cancel: {
                    text: "Cancel",
                    btnClass: 'btn-default'
                }
            }
        });
    });
});
