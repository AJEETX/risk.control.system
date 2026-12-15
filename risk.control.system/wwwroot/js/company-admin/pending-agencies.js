$(document).ready(function () {
    var table = $("#dataTable").DataTable({
        ajax: {
            url: '/api/Company/PendingAgency',
            type: 'GET',
            dataType: 'json',
            dataSrc: function (json) {
                return json; // Return table data
            },
            data: function (result) {
                console.log("Data before sending:", result); // Debugging
            },
            error: DataTableErrorHandler
        },
        columnDefs: [
            {
                className: 'max-width-column-name', // Apply the CSS class,
                targets: 3                      // Index of the column to style
            },
            {
                className: 'max-width-column', // Apply the CSS class,
                targets: 4                      // Index of the column to style
            },
            {
                className: 'max-width-column-name', // Apply the CSS class,
                targets: 9                      // Index of the column to style
            },
            {
                className: 'max-width-column-name', // Apply the CSS class,
                targets: 10                      // Index of the column to style
            }],
        order: [[10, 'desc']],
        fixedHeader: true,
        processing: true,
        paging: true,
        language: {
            loadingRecords: '&nbsp;',
            processing: '<i class="fas fa-sync fa-spin fa-4x fa-fw"></i><span class="sr-only">Loading...</span>'
        },
        columns: [
            /* Name of the keys from
            data file source */
            {
                "sDefaultContent": "<span class='i-orangered'><i class='fas fa-exclamation-triangle' data-bs-toggle='tooltip' title='Incomplete/Inactive'></i></span>",
                "bSortable": false,
                "mRender": function (data, type, row) {
                    if (!row.status && !row.canOnboard) {
                        return "<span class='i-red'><i class='fas fa-exclamation-triangle' data-bs-toggle='tooltip' title='Incomplete & Inactive'></i></span>";
                    }
                    else if (row.status && !row.canOnboard) {
                        return "<span class='i-orangered'><i class='fas fa-exclamation-triangle' data-bs-toggle='tooltip' title='Incomplete'></i></span>";
                    }
                    else if (!row.status && row.canOnboard) {
                        return "<span class='i-grey'><i class='fas fa-exclamation-triangle' data-bs-toggle='tooltip' title='Inactive'></i></span>";
                    }
                    else if (row.status && row.canOnboard) {
                        var img = '<input class="vendors" name="vendors" type="checkbox" id="' + row.id + '"  value="' + row.id + '" data-bs-toggle="tooltip" title="Select Agency to empanel or reject" />';
                        return img;
                    }
                }
            },
            {
                "data": "id", "name": "Id", "bVisible": false
            },
            {
                "sDefaultContent": "",
                "bSortable": false,
                "mRender": function (data, type, row) {
                    var img = '<img alt="' + row.name + '" title="' + row.name + '" src="' + row.document + '" class="profile-image doc-profile-image" data-bs-toggle="tooltip"/>';
                    return img;
                }
            },
            {
                "data": "domain",
                "mRender": function (data, type, row) {
                    return '<span title="' + row.name + '" data-bs-toggle="tooltip" class="blue">' + data + '</span>'
                }
            },
            {
                "data": "address",
                "bSortable": false,
                "mRender": function (data, type, row) {
                    return '<span title="' + row.address + '" data-bs-toggle="tooltip">' + data + '</span>'
                }
            },
            {
                "data": "district",
                "mRender": function (data, type, row) {
                    return '<span title="' + data + '" data-bs-toggle="tooltip">' + data + '</span>'
                }
            },
            {
                "data": "state",
                "mRender": function (data, type, row) {
                    return '<span title="' + data + '" data-bs-toggle="tooltip">' + data + '</span>'
                }
            },
            {
                "data": "country",
                "mRender": function (data, type, row) {
                    return '<span title="' + row.country + '" data-bs-toggle="tooltip"> <img alt="' + data + '" title="' + data + '" src="' + row.flag + '" class="flag-icon" data-bs-toggle="tooltip"/>' + data + '</span>';
                }
            },
            {
                "data": "pinCode",
                "mRender": function (data, type, row) {
                    return '<span title="' + data + '" data-bs-toggle="tooltip">' + data + '</span>'
                }
            },
            {
                "data": "updateBy",
                "mRender": function (data, type, row) {
                    return '<span title="' + row.updateBy + '" data-bs-toggle="tooltip">' + data + '</span>'
                }
            },
            {
                "data": "updated",
                "render": function (data, type, row) {
                    if (!data) return '';
                    let date = new Date(data);
                    var localDate = date.toLocaleString('en-IN', {
                        day: '2-digit',
                        month: 'short',
                        year: 'numeric',
                        hour: '2-digit',
                        minute: '2-digit',
                        second: '2-digit',
                        hour12: true
                    });
                    return `<span title="${localDate}" data-bs-toggle="tooltip"><small><strong>${localDate}</strong></small></span>`;
                }
            },
            {
                "sDefaultContent": '<button disabled class="btn btn-xs btn-danger"><i class="fas fa-trash"></i> Delete</a>',
                "data": "deletable",
                "bSortable": false,
                "mRender": function (data, type, row) {
                    var buttons = "";
                    buttons += `<a data-id="${row.id}" class="btn btn-xs btn-info"><i class="fas fa-search"></i> View</a> &nbsp;`;
                   
                    return buttons;
                }
            },
            {
                "data": "isUpdated",
                bVisible: false
            },
            {
                "data": "lastModified",
                bVisible: false
            }
        ],
        "rowCallback": function (row, data, index) {
            if (!data.status) {
                $('td', row).addClass('lightgrey');
            } else {
                $('td', row).removeClass('lightgrey');
            }
            $('.btn-warning', row).addClass('btn-black-color');
        },
        "drawCallback": function (settings, start, end, max, total, pre) {
            var rowCount = (this.fnSettings().fnRecordsTotal()); // total number of rows
            if (rowCount > 0) {
                $('#empanel-vendors').prop('disabled', false);
                $('#reject-vendors').prop('disabled', false);
            }
            // Reinitialize Bootstrap 5 tooltips
            var tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
            tooltipTriggerList.map(function (el) {
                return new bootstrap.Tooltip(el, {
                    html: true,
                    sanitize: false   // ⬅⬅⬅ THIS IS THE FIX
                });
            });
        }
    });
    $('body').on('click', 'a.btn-info', function (e) {
        e.preventDefault();
        const id = $(this).data('id');
        showedit(id, this);
    });
    function showedit(id, element) {
        id = String(id).replace(/[^a-zA-Z0-9_-]/g, "");
        $("body").addClass("submit-progress-bg");
        setTimeout(() => $(".submit-progress").removeClass("hidden"), 1);

        showSpinnerOnButton(element, "View");

        const url = `/PendingAgency/Profile/${encodeURIComponent(id)}`;

        setTimeout(() => {
            window.location.href = url;
        }, 1000);
    }
    function showSpinnerOnButton(selector, spinnerText) {
        $(selector).html(`<i class='fas fa-sync fa-spin'></i> ${spinnerText}`);
    }

    $('#dataTable').on('draw.dt', function () {
        $('[data-toggle="tooltip"]').tooltip({
            animated: 'fade',
            placement: 'top',
            html: true
        });
    });

    table.on('draw', function () {
        table.rows().every(function () {
            var data = this.data(); // Get row data
            console.log(data); // Debug row data

            if (data.isUpdated) { // Check if the row should be highlighted
                var rowNode = this.node();

                // Highlight the row
                $(rowNode).addClass('highlight-new-user');

                // Optionally, remove the highlight after a delay
                setTimeout(function () {
                    $(rowNode).removeClass('highlight-new-user');
                }, 3000);
            }
        });
    });
    let askConfirmation = false;
    let selectedAction = null;
    // Helper to collect unique checked vendor values across ALL DataTable rows (including paged, filtered, and responsive child rows)
    function getCheckedVendorValues() {
        var values = new Set();

        // 1. All rows known to DataTables (covers non-visible pages & search filters)
        table.$("input[type='checkbox'].vendors:checked").each(function () {
            if (this.value) {
                values.add(this.value);
            }
        });

        // 2. Any responsive child rows rendered outside a standard row node
        $("#dataTable input[type='checkbox'].vendors:checked").each(function () {
            if (this.value) {
                values.add(this.value);
            }
        });

        return Array.from(values);
    }

    function getCheckedVendorsCount() {
        return getCheckedVendorValues().length;
    }

    function updateActionButtonsState() {
        var hasSelection = getCheckedVendorsCount() > 0;
        $('#empanel-vendors, #reject-vendors').prop('disabled', !hasSelection);
    }

    // Track which submit button was clicked
    $('#empanel-vendors, #reject-vendors').on('click', function () {
        selectedAction = $(this).data('action'); // "Approve" or "Reject"
        $('#actionType').val(selectedAction);
    });

    // Handle click on "Select all" control
    $('#checkall').on('click', function () {
        var rows = table.rows({ 'search': 'applied' }).nodes();
        $("input[type='checkbox'].vendors", rows).prop('checked', this.checked);
        updateActionButtonsState();
    });

    // Handle click on row checkbox (including inside responsive child rows)
    $('#dataTable').on('change', "input[type='checkbox'].vendors", function () {
        if (!this.checked) {
            var el = $('#checkall').get(0);
            if (el && el.checked && ('indeterminate' in el)) {
                el.indeterminate = true;
            }
        }
        updateActionButtonsState();
    });

    // Handle form submission event
    $('#checkboxes').on('submit', function (e) {
        var form = this;
        var actionName = selectedAction || $('#actionType').val() || 'Approved';
        var isReject = actionName === 'Rejected';
        var checkedValues = getCheckedVendorValues();
        var titleName = isReject ? 'Reject' : 'Approve';
        if (checkedValues.length === 0) {
            e.preventDefault();
            $.alert({
                title: titleName,
                content: isReject
                    ? "Please select at least one agency to reject."
                    : "Please select an agency to approve.",
                icon: 'fas fa-exclamation-triangle',
                type: isReject ? 'red' : 'green',
                closeIcon: true,
                buttons: {
                    cancel: {
                        text: "SELECT",
                        btnClass: isReject ? 'btn-danger' : 'btn-success'
                    }
                }
            });
            return;
        }

        if (!askConfirmation) {
            e.preventDefault();
            $.confirm({
                title: isReject ? "Confirm Reject" : "Confirm Approve",
                content: function () {
                    var promptText = isReject
                        ? "Are you sure you want to reject the selected agencies?"
                        : "Are you sure you want to approve the selected agencies?";
                    var placeholder = isReject
                        ? "Enter reason / comment for rejection..."
                        : "Optional comment for approval...";

                    return '' +
                        '<div class="mb-2">' + promptText + '</div>' +
                        '<div class="form-group mb-0">' +
                        '<label for="popupComment" class="form-label small font-weight-bold">Remarks' + (isReject ? ' <span class="text-danger">*</span>' : ' (Optional)') + '</label>' +
                        '<textarea id="popupComment" class="form-control" rows="2" maxlength="500" placeholder="' + placeholder + '"></textarea>' +
                        '<div id="popupCommentError" class="text-danger small mt-1 d-none">Please enter a comment before rejecting.</div>' +
                        '</div>';
                },
                icon: isReject ? 'fas fa-thumbs-down' : 'fas fa-handshake',
                type: isReject ? 'red' : 'green',
                closeIcon: true,
                buttons: {
                    confirm: {
                        text: "Submit",
                        btnClass: isReject ? 'btn-danger' : 'btn-success',
                        action: function () {
                            var commentVal = (this.$content.find('#popupComment').val() || '').trim();
                            var $error = this.$content.find('#popupCommentError');
                            var $textarea = this.$content.find('#popupComment');

                            // Require a comment when rejecting (remove this block if optional for Reject too)
                            if (isReject && !commentVal) {
                                $textarea.addClass('is-invalid');
                                $error.removeClass('d-none');
                                $textarea.focus();
                                return false; // Keep popup open
                            }

                            $textarea.removeClass('is-invalid');
                            $error.addClass('d-none');

                            askConfirmation = true;
                            $('#actionType').val(actionName);
                            $('#remarks').val(commentVal);

                            // Write one clean hidden input per selected vendor right inside <form>
                            $(form).find('input.dt-submit-vendor').remove();
                            checkedValues.forEach(function (val) {
                                $(form).append(
                                    $('<input>', {
                                        type: 'hidden',
                                        class: 'dt-submit-vendor',
                                        name: 'vendors',
                                        value: val
                                    })
                                );
                            });

                            $("body").addClass("submit-progress-bg");
                            setTimeout(function () {
                                $(".submit-progress").removeClass("hidden");
                            }, 1);

                            var activeBtn = isReject ? $('#reject-vendors') : $('#empanel-vendors');
                            activeBtn.html("<i class='fas fa-sync fa-spin' aria-hidden='true'></i> " + actionName);

                            $('html *').css('cursor', 'not-allowed');
                            $('html a *, html button *').css('pointer-events', 'none');

                            // Disable visible controls, excluding ALL hidden inputs (#actionType, #remarks, .dt-submit-vendor)
                            var article = document.getElementById("article");
                            if (article) {
                                var controls = article.querySelectorAll('button, a, select, textarea, input:not([type="hidden"])');
                                for (var i = 0; i < controls.length; i++) {
                                    controls[i].disabled = true;
                                }
                            }

                            form.submit();
                        }
                    },
                    cancel: {
                        text: "Cancel",
                        btnClass: 'btn-default',
                        action: function () {
                            selectedAction = null;
                            $('#actionType').val('');
                            $('#remarks').val('');
                        }
                    }
                },
                onContentReady: function () {
                    this.$content.find('#popupComment').trigger('focus');
                    if (isReject) {
                        var $textarea = this.$content.find('#popupComment');
                        var $error = this.$content.find('#popupCommentError');

                        $textarea.on('input paste', function () {
                            if (($(this).val() || '').trim().length > 0) {
                                $textarea.removeClass('is-invalid');
                                $error.addClass('d-none');
                            }
                        });
                    }
                    
                }
            });
        }
    });
});