$(function () {

    $('#submit-empanel').on('click', function (e) {
        e.preventDefault();

        const $btn = $(this);
        const vendorId = $btn.data('vendor-id') || $('#empanel-vendor-id').val();
        const agencyName = $btn.data('agency-name') || 'this agency';

        $.confirm({
            title: 'Confirm Submit to Empanel',
            icon: 'fas fa-bookmark',
            type: 'green',
            content: `
				<p>Are you sure you want to submit <strong>${agencyName}</strong> for empanelment?</p>
				<div class="form-group mb-0">
					<label for="jconfirm-remarks" class="font-weight-normal">Remarks</label>
					<textarea id="jconfirm-remarks" class="form-control" rows="2" placeholder="Enter remarks (optional)..."></textarea>
				</div>`,
            buttons: {
                confirm: {
                    text: 'Submit',
                    btnClass: 'btn-success',
                    action: function () {
                        const remarks = this.$content.find('#jconfirm-remarks').val()?.trim() || '';

                        $('#empanel-vendor-id').val(vendorId);
                        $('#empanel-remarks').val(remarks);
                        $('.submit-progress').removeClass('hidden');
                        $('#empanel-form').trigger('submit');
                    }
                },
                cancel: {
                    text: 'Cancel',
                    btnClass: 'btn-default'
                }
            },
            onContentReady: function () {
                this.$content.find('#jconfirm-remarks').trigger('focus');
            }
        });
    });

    $('#approve-empanel, #reject-empanel').on('click', function () {
        var $btn = $(this);
        var actionType = $btn.data('action'); // "Approved" or "Rejected"
        var vendorId = $btn.data('vendor-id');
        var agencyName = $btn.data('agency-name') || 'this agency';

        var isApprove = actionType === 'Approved';
        var titleText = isApprove ? 'Confirm Approve to Empanel' : 'Confirm Reject Agency';
        var themeColor = isApprove ? 'green' : 'red';
        var confirmBtnClass = isApprove ? 'btn-success' : 'btn-danger';
        var confirmBtnText = isApprove ? 'Approve' : 'Reject';
        var promptText = isApprove
            ? 'Approve <strong>' + $('<div>').text(agencyName).html() + '</strong> for empanelment?'
            : 'Reject <strong>' + $('<div>').text(agencyName).html() + '</strong>?';
        var remarksLabel = isApprove ? 'Remarks (optional)' : 'Remarks <span class="text-danger">*</span>';

        $.confirm({
            title: titleText,
            icon: isApprove ? 'fas fa-handshake' : 'fas fa-thumbs-down',
            type: themeColor,
            closeIcon: true,
            content:
                '<div class="form-group mt-2">' +
                '  <p class="mb-2">' + promptText + '</p>' +
                '  <label for="empanel-confirm-remarks" class="form-label">' + remarksLabel + '</label>' +
                '  <textarea id="empanel-confirm-remarks" class="form-control" rows="2" maxlength="500" placeholder="Enter remarks..."></textarea>' +
                '  <div id="empanel-remarks-error" class="text-danger small mt-1 d-none">Remarks are required when rejecting an agency.</div>' +
                '</div>',
            buttons: {
                confirm: {
                    text: confirmBtnText,
                    btnClass: confirmBtnClass,
                    action: function () {
                        var $textarea = this.$content.find('#empanel-confirm-remarks');
                        var $error = this.$content.find('#empanel-remarks-error');
                        var remarksText = ($textarea.val() || '').trim();

                        if (!isApprove && remarksText.length === 0) {
                            $textarea.addClass('is-invalid');
                            $error.removeClass('d-none');
                            $textarea.focus();
                            return false; // Keep jconfirm open
                        }

                        $textarea.removeClass('is-invalid');
                        $error.addClass('d-none');

                        $('#empanel-vendor-id').val(vendorId);
                        $('#actionType').val(actionType);
                        $('#remarks').val(remarksText);

                        var $form = $('#empanel-form');
                        $form.find('button').prop('disabled', true);
                        $form[0].submit();
                    }
                },
                cancel: {
                    text: 'Cancel',
                    btnClass: 'btn-default'
                }
            },
            onContentReady: function () {
                this.$content.find('#empanel-confirm-remarks').trigger('focus');
                var $textarea = this.$content.find('#empanel-confirm-remarks');
                var $error = this.$content.find('#empanel-remarks-error');

                $textarea.on('input paste', function () {
                    if (($(this).val() || '').trim().length > 0) {
                        $textarea.removeClass('is-invalid');
                        $error.addClass('d-none');
                    }
                });
            }
        });
    });

    $('#submit-depanel').on('click', function () {
        var $btn = $(this);
        var vendorId = $btn.data('vendor-id');
        var agencyName = $btn.data('agency-name') || 'this agency';
        var safeAgencyName = $('<div>').text(agencyName).html();

        $.confirm({
            title: 'Confirm Depanel Agency',
            icon: 'fas fa-bookmark',
            type: 'orange',
            closeIcon: true,
            content:
                '<div class="form-group mt-2">' +
                '  <p class="mb-2">Are you sure you want to depanel <strong>' + safeAgencyName + '</strong>?</p>' +
                '  <label for="depanel-confirm-remarks" class="form-label">Remarks <span class="text-danger">*</span></label>' +
                '  <textarea id="depanel-confirm-remarks" class="form-control" rows="2" maxlength="500" placeholder="Enter reason for depaneling..."></textarea>' +
                '  <div id="depanel-remarks-error" class="text-danger small mt-1 d-none">Remarks are required to depanel an agency.</div>' +
                '</div>',
            buttons: {
                confirm: {
                    text: 'Depanel',
                    btnClass: 'btn-warning',
                    action: function () {
                        var $textarea = this.$content.find('#depanel-confirm-remarks');
                        var $error = this.$content.find('#depanel-remarks-error');
                        var remarksText = ($textarea.val() || '').trim();

                        if (remarksText.length === 0) {
                            $textarea.addClass('is-invalid');
                            $error.removeClass('d-none');
                            $textarea.focus();
                            return false; // Keep jconfirm open
                        }

                        $textarea.removeClass('is-invalid');
                        $error.addClass('d-none');

                        $('#depanel-vendor-id').val(vendorId);
                        $('#depanel-remarks').val(remarksText);

                        var $form = $('#depanel-form');
                        $btn.prop('disabled', true)
                            .html('<i class="fas fa-sync fa-spin"></i> Depaneling...');
                        $form[0].submit();
                    }
                },
                cancel: {
                    text: 'Cancel',
                    btnClass: 'btn-default'
                }
            },
            onContentReady: function () {
                this.$content.find('#depanel-confirm-remarks').trigger('focus');
                var $textarea = this.$content.find('#depanel-confirm-remarks');
                var $error = this.$content.find('#depanel-remarks-error');

                $textarea.on('input paste', function () {
                    if (($(this).val() || '').trim().length > 0) {
                        $textarea.removeClass('is-invalid');
                        $error.addClass('d-none');
                    }
                });
            }
        });
    });
});
