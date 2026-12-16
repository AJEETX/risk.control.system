$(document).ready(function () {

    var askConfirmation = true;
    $('#create-form').on('submit', function (e) {
        if (askConfirmation) {
            e.preventDefault();
            $.confirm({
                title: "Confirm Assign<sub>auto</sub>",
                content: "Are you sure to Assign<sub>auto</sub> ?",
                icon: 'fas fa-random',
                type: 'orange',
                closeIcon: true,
                buttons: {
                    confirm: {
                        text: "Assign <sub>auto</sub>",
                        btnClass: 'btn-warning',
                        action: function () {
                            askConfirmation = false;

                            $("body").addClass("submit-progress-bg");
                            // Wrap in setTimeout so the UI
                            // can update the spinners
                            setTimeout(function () {
                                $(".submit-progress").removeClass("hidden");
                            }, 1);
                            
                            $('#assign-list').html("<i class='fas fa-sync fa-spin' aria-hidden='true'></i> Assign<sub>auto</sub>");
                            disableAllInteractiveElements();

                            $('#create-form').submit();
                            var article = document.getElementById("article");
                            if (article) {
                                var nodes = article.getElementsByTagName('*');
                                for (var i = 0; i < nodes.length; i++) {
                                    nodes[i].disabled = true;
                                }
                            }
                        }
                    },
                    cancel: {
                        text: "Cancel",
                        btnClass: 'btn-default'
                    }
                }
            });
        }
    })

    $('#create-policy').on('click', function () {
        $("body").addClass("submit-progress-bg");
        // Wrap in setTimeout so the UI
        // can update the spinners
        setTimeout(function () {
            $(".submit-progress").removeClass("hidden");
        }, 1);

        $('#create-policy').html("<i class='fas fa-sync fa-spin' aria-hidden='true'></i> Add  Case");
        disableAllInteractiveElements();

        var article = document.getElementById("article");
        if (article) {
            var nodes = article.getElementsByTagName('*');
            for (var i = 0; i < nodes.length; i++) {
                nodes[i].disabled = true;
            }
        }
    });
    $('#edit-policy').on('click', function () {
        $("body").addClass("submit-progress-bg");
        // Wrap in setTimeout so the UI
        // can update the spinners
        setTimeout(function () {
            $(".submit-progress").removeClass("hidden");
        }, 1);
        
        $('#edit-policy').html("<i class='fas fa-sync fa-spin' aria-hidden='true'></i> Edit  Case");
        disableAllInteractiveElements();

        var article = document.getElementById("article");
        if (article) {
            var nodes = article.getElementsByTagName('*');
            for (var i = 0; i < nodes.length; i++) {
                nodes[i].disabled = true;
            }
        }
    });

    $('a#add-customer').on('click', function () {
        $("body").addClass("submit-progress-bg");
        // Wrap in setTimeout so the UI
        // can update the spinners
        setTimeout(function () {
            $(".submit-progress").removeClass("hidden");
        }, 1);
        
        $('#add-customer').html("<i class='fas fa-sync fa-spin' aria-hidden='true'></i> Add Customer");
        disableAllInteractiveElements();

        var article = document.getElementById("article");
        if (article) {
            var nodes = article.getElementsByTagName('*');
            for (var i = 0; i < nodes.length; i++) {
                nodes[i].disabled = true;
            }
        }
    });

    $('#edit-customer').on('click', function () {
        $("body").addClass("submit-progress-bg");
        // Wrap in setTimeout so the UI
        // can update the spinners
        setTimeout(function () {
            $(".submit-progress").removeClass("hidden");
        }, 1);
        
        $('#edit-customer').html("<i class='fas fa-sync fa-spin' aria-hidden='true'></i> Edit Customer");
        disableAllInteractiveElements();

        var article = document.getElementById("article");
        if (article) {
            var nodes = article.getElementsByTagName('*');
            for (var i = 0; i < nodes.length; i++) {
                nodes[i].disabled = true;
            }
        }
    });

    $('#add-beneficiary').on('click', function () {
        $("body").addClass("submit-progress-bg");
        // Wrap in setTimeout so the UI
        // can update the spinners
        setTimeout(function () {
            $(".submit-progress").removeClass("hidden");
        }, 1);
        
        $('#add-beneficiary').html("<i class='fas fa-sync fa-spin' aria-hidden='true'></i> Add Beneficiary");
        disableAllInteractiveElements();

        var article = document.getElementById("article");
        if (article) {
            var nodes = article.getElementsByTagName('*');
            for (var i = 0; i < nodes.length; i++) {
                nodes[i].disabled = true;
            }
        }
    });

    $('#edit-beneficiary').on('click', function () {
        $("body").addClass("submit-progress-bg");
        // Wrap in setTimeout so the UI
        // can update the spinners
        setTimeout(function () {
            $(".submit-progress").removeClass("hidden");
        }, 1);
        
        $('#edit-beneficiary').html("<i class='fas fa-sync fa-spin' aria-hidden='true'></i> Edit Beneficiary");
        disableAllInteractiveElements();

        var article = document.getElementById("article");
        if (article) {
            var nodes = article.getElementsByTagName('*');
            for (var i = 0; i < nodes.length; i++) {
                nodes[i].disabled = true;
            }
        }
    });

    $('#assign-manual-list').on('click', function () {
        $("body").addClass("submit-progress-bg");
        // Wrap in setTimeout so the UI
        // can update the spinners
        setTimeout(function () {
            $(".submit-progress").removeClass("hidden");
        }, 1);
        
        $('#assign-manual-list').html("<i class='fas fa-sync fa-spin' aria-hidden='true'></i> Assign<b><sub>manual</sub></b>");
        disableAllInteractiveElements();

        var article = document.getElementById("article");
        if (article) {
            var nodes = article.getElementsByTagName('*');
            for (var i = 0; i < nodes.length; i++) {
                nodes[i].disabled = true;
            }
        }
    });

    $('#remarks').on('keydown', function () {
        var report = $('#remarks').val();
        if (report != '') {
            //Enable the submit button.
            $('#submit-case').attr("disabled", false);
        } else {
            //If it is not checked, disable the button.
            $('#submit-case').attr("disabled", true);
        }
    })

    $('#remarks').on('blur', function () {
        var report = $('#remarks').val();
        if (report != '') {
            //Enable the submit button.
            $('#submit-case').attr("disabled", false);
        } else {
            //If it is not checked, disable the button.
            $('#submit-case').attr("disabled", true);
        }
    })

    $('#withdraw-information-popup').on('click', function (e) {
        $.alert(
            {
                title: " Withdraw Case !",
                content: "<small>The case can not be withdrawn. <br />See Status or <i class='fas fa-clock'></i> Timeline section for more info</small>",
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
    var withdrawAskConfirmation = true;
    $('#withdraw-form').submit(function (e) {
        var form = this;

        if (withdrawAskConfirmation) {
            e.preventDefault();
            $.confirm({
                title: "Confirm withdrawal",
                content: function () {
                    return '' +
                        '<div class="mb-2">Are you sure you want to withdraw this case?</div>' +
                        '<div class="form-group mb-0">' +
                        '<label for="withdrawReasonInput" class="form-label small font-weight-bold">Reason / Remarks <span class="text-danger">*</span></label>' +
                        '<textarea id="withdrawReasonInput" class="form-control form-control-sm" rows="2" maxlength="500" placeholder="Enter reason for withdrawal..."></textarea>' +
                        '<div id="withdrawReasonError" class="text-danger small mt-1 d-none">Please enter a reason for withdrawal.</div>' +
                        '</div>';
                },
                icon: 'fas fa-undo',
                closeIcon: true,
                type: 'red',
                buttons: {
                    confirm: {
                        text: "Withdraw",
                        btnClass: 'btn-danger',
                        action: function () {
                            var reasonVal = (this.$content.find('#withdrawReasonInput').val() || '').trim();

                            var $textarea = this.$content.find('#withdrawReasonInput');
                            var $error = this.$content.find('#withdrawReasonError');

                            // Remove this check if reason is optional
                            if (!reasonVal) {
                                $textarea.addClass('is-invalid');
                                $error.removeClass('d-none');
                                $textarea.focus();

                                return false;
                            }

                            $textarea.removeClass('is-invalid');
                            $error.addClass('d-none');

                            withdrawAskConfirmation = false;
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

                            // Native form.submit() avoids re-entering jQuery submit and keeps #withdrawReason intact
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