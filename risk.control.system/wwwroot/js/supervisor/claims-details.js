$(document).ready(function () {

    $('#allocatedcase').on('click', function () {
        $("body").addClass("submit-progress-bg");

        setTimeout(function () {
            $(".submit-progress").removeClass("hidden");
        }, 1);

        $('#allocatedcase').html("<i class='fas fa-sync fa-spin' aria-hidden='true'></i> Allocate");
        disableAllInteractiveElements();

        $('#radioButtons').submit();
        var article = document.getElementById("article");
        if (article) {
            var nodes = article.getElementsByTagName('*');
            for (var i = 0; i < nodes.length; i++) {
                nodes[i].disabled = true;
            }
        }
    });

    var askConfirmation = true;
    $('#decline-information-popup').on('click', function (e) {
        $.alert(
            {
                title: " Decline Case !",
                content: "<small>This Case can not be declined as per the status.</small>",
                icon: 'fas fa-info',
                animationBounce: 2.5,
                type: 'red',
                closeIcon: true,
                buttons: {
                    cancel: {
                        text: "CLOSE",
                        btnClass: 'btn-danger'
                    }
                }
            }
        );
    });

    $('#create-form').submit(function (e) {
        var form = this;

        if (askConfirmation) {
            e.preventDefault();
            $.confirm({
                title: "Confirm DECLINE",
                content: function () {
                    return '' +
                        '<div class="mb-2">Are you sure you want to decline?</div>' +
                        '<div class="form-group mb-0">' +
                        '<label for="declineReasonInput" class="form-label small font-weight-bold">Decline Reason <span class="text-danger">*</span></label>' +
                        '<textarea id="declineReasonInput" class="form-control form-control-sm" rows="2" maxlength="500" placeholder="Enter reason for declining..."></textarea>' +
                        '<div id="declineReasonError" class="text-danger small mt-1 d-none">Please enter a decline reason.</div>' +
                        '</div>';
                },
                icon: 'fas fa-undo',
                closeIcon: true,
                type: 'red',
                buttons: {
                    confirm: {
                        text: "DECLINE ",
                        btnClass: 'btn-danger',
                        action: function () {
                            var reasonVal = (this.$content.find('#declineReasonInput').val() || '').trim();

                            var $textarea = this.$content.find('#declineReasonInput');
                            var $error = this.$content.find('#declineReasonError');

                            // Remove this block if decline reason should be optional
                            if (!reasonVal) {
                                $textarea.addClass('is-invalid');
                                $error.removeClass('d-none');
                                $textarea.focus();

                                return false;
                            }

                            $textarea.removeClass('is-invalid');
                            $error.addClass('d-none');

                            askConfirmation = false;
                            $('#declineReason').val(reasonVal);

                            $("body").addClass("submit-progress-bg");
                            setTimeout(function () {
                                $(".submit-progress").removeClass("hidden");
                            }, 1);

                            $('#submit-case').html("<i class='fas fa-sync fa-spin' aria-hidden='true'></i> Decline");
                            if (typeof disableAllInteractiveElements === 'function') {
                                disableAllInteractiveElements();
                            }

                            var article = document.getElementById("article");
                            if (article) {
                                var controls = article.querySelectorAll('button, a, select, textarea, input:not([type="hidden"])');
                                for (var i = 0; i < controls.length; i++) {
                                    controls[i].disabled = true;
                                }
                            }

                            // Native form.submit() avoids re-entering jQuery submit and keeps #declineReason intact
                            form.submit();
                        }
                    },
                    cancel: {
                        text: "Cancel",
                        btnClass: 'btn-default',
                        action: function () {
                            $('#declineReason').val('');
                        }
                    }
                },
                onContentReady: function () {
                    this.$content.find('#declineReasonInput').trigger('focus');
                    var $textarea = this.$content.find('#declineReasonInput');
                    var $error = this.$content.find('#declineReasonError');

                    $textarea.on('input paste', function () {
                        if (($(this).val() || '').trim().length > 0) {
                            $textarea.removeClass('is-invalid');
                            $error.addClass('d-none');
                        }
                    });
                }
            });
        }
    });

    $('#withdraw-form').submit(function (e) {
        var form = this;

        if (askConfirmation) {
            e.preventDefault();
            $.confirm({
                title: "Confirm WITHDRAW",
                content: function () {
                    return '' +
                        '<div class="mb-2">Are you sure you want to withdraw this case from the agent?</div>' +
                        '<div class="form-group mb-0">' +
                        '<label for="withdrawReasonInput" class="form-label small font-weight-bold">Remarks <span class="text-danger">*</span></label>' +
                        '<textarea id="withdrawReasonInput" class="form-control form-control-sm" rows="2" maxlength="500" placeholder="Enter remarks for withdrawal..."></textarea>' +
                        '<div id="withdrawReasonError" class="text-danger small mt-1 d-none">Please enter remarks before withdrawing.</div>' +
                        '</div>';
                },
                icon: 'fas fa-undo',
                closeIcon: true,
                type: 'red',
                buttons: {
                    confirm: {
                        text: "WITHDRAW ",
                        btnClass: 'btn-danger',
                        action: function () {
                            var reasonVal = (this.$content.find('#withdrawReasonInput').val() || '').trim();

                            var $textarea = this.$content.find('#withdrawReasonInput');
                            var $error = this.$content.find('#withdrawReasonError');

                            // Remove this block if remarks should be optional
                            if (!reasonVal) {
                                $textarea.addClass('is-invalid');
                                $error.removeClass('d-none');
                                $textarea.focus();

                                return false;
                            }

                            $textarea.removeClass('is-invalid');
                            $error.addClass('d-none');

                            askConfirmation = false;
                            $('#withdrawReason').val(reasonVal);

                            $("body").addClass("submit-progress-bg");
                            setTimeout(function () {
                                $(".submit-progress").removeClass("hidden");
                            }, 1);

                            $('#submit-case').html("<i class='fas fa-sync fa-spin' aria-hidden='true'></i> Withdraw");
                            if (typeof disableAllInteractiveElements === 'function') {
                                disableAllInteractiveElements();
                            }

                            var article = document.getElementById("article");
                            if (article) {
                                var controls = article.querySelectorAll('button, a, select, textarea, input:not([type="hidden"])');
                                for (var i = 0; i < controls.length; i++) {
                                    controls[i].disabled = true;
                                }
                            }

                            // Native form.submit() avoids re-entering jQuery submit and keeps hidden inputs intact
                            form.submit();
                        }
                    },
                    cancel: {
                        text: "Cancel",
                        btnClass: 'btn-default',
                        action: function () {
                            $('#withdrawReason').val('');
                        }
                    }
                },
                onContentReady: function () {
                    this.$content.find('#withdrawReasonInput').trigger('focus');
                    var $textarea = this.$content.find('#withdrawReasonInput');
                    var $error = this.$content.find('#withdrawReasonError');

                    $textarea.on('input paste', function () {
                        if (($(this).val() || '').trim().length > 0) {
                            $textarea.removeClass('is-invalid');
                            $error.addClass('d-none');
                        }
                    });
                }
            });
        }
    });
});

