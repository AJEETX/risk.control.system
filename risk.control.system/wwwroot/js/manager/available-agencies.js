$(document).ready(function () {
    function escapeHtmlAttr(value) {
        return String(value ?? '')
            .replace(/&/g, '&amp;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#39;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;');
    }
    var table = $("#dataTable").DataTable({
        ajax: {
            url: '/api/Company/AvailableAgency',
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
                        var img = '<input class="vendors" name="vendors" type="checkbox" id="' + row.id + '"  value="' + row.id + '" data-bs-toggle="tooltip" title="Select Agency to submit to empanel" />';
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
                    var rawStatus = row.empanelStatus ?? row.EmpanelStatus;
                    var status = String(row.empanelStatus ?? row.EmpanelStatus ?? '').trim().toUpperCase();
                    var remarks = String(row.actionRemarks ?? row.ActionRemarks ?? '').trim();
                    var agencyName = String(row.name ?? '').trim();
                    var domainText = escapeHtmlAttr(data ?? '');

                    var titleParts = [];
                    if (agencyName) {
                        titleParts.push(agencyName);
                    }

                    var badgeHtml = '';

                    if (status === 'REJECTED' || status === 'DEPANELED') {
                        badgeHtml = '<sup class="text-danger font-weight-bold ms-1" data-bs-toggle="tooltip" title="' + escapeHtmlAttr(status) + '">*</sup>';
                        if (remarks) {
                            titleParts.push('Remarks: ' + remarks);
                        }
                    } else if (status === 'CREATED') {
                        badgeHtml = '<sup class="text-warning domain-new-star" data-bs-toggle="tooltip" title="New"><i class="fas fa-star"></i></sup>';
                    }

                    var combinedTitle = escapeHtmlAttr(titleParts.join(' | '));

                    return '<span title="' + combinedTitle + '" data-bs-toggle="tooltip" class="blue">' + domainText + '</span>' + badgeHtml;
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
                    buttons += `<a data-id="${row.id}" class="btn btn-xs btn-warning"><i class="fas fa-edit"></i> Edit</a> &nbsp;`;
                    if (data) {
                        buttons += '<button id="' + row.id + '" class="btn btn-xs btn-danger"><i class="fa fa-trash "></i> Delete </button>';
                    }
                    else {
                        buttons += '<button disabled class="btn btn-xs btn-danger" data-bs-toggle="tooltip" title="Delete Disabled"><i class="fa fa-trash"></i> Delete</a>';
                    }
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
    $('body').on('click', 'a.btn-warning', function (e) {
        e.preventDefault();
        const id = $(this).data('id');
        showedit(id, this);
    });
    function showedit(id, element) {
        id = String(id).replace(/[^a-zA-Z0-9_-]/g, "");
        $("body").addClass("submit-progress-bg");
        setTimeout(() => $(".submit-progress").removeClass("hidden"), 1);

        showSpinnerOnButton(element, "Edit");

        const url = `/AvailableAgency/Profile/${encodeURIComponent(id)}`;

        setTimeout(() => {
            window.location.href = url;
        }, 1000);
    }
    function showSpinnerOnButton(selector, spinnerText) {
        $(selector).html(`<i class='fas fa-sync fa-spin'></i> ${spinnerText}`);
    }

    $('#dataTable tbody').on('click', '.btn-danger', function (e) {
        e.preventDefault();
        var $btn = $(this);
        var $spinner = $(".submit-progress"); // global spinner (you already have this)

        var id = $(this).attr('id');
        var url = '/AvailableAgency/Delete'; // Replace with your actual API URL
        if (id == undefined) {
            $.alert({
                title: 'Error!',
                content: `Can't delete the Agency.`,
                type: 'red'
            });
            $('#dataTable').DataTable().ajax.reload(null, false);

        } else {
            $.confirm({
                title: 'Confirm Deletion',
                content: 'Are you sure you want to delete this Agency?',
                type: 'red',
                icon: 'fas fa-trash',
                buttons: {
                    confirm: {
                        text: 'Yes, delete it',
                        btnClass: 'btn-red',
                        action: function () {
                            $spinner.removeClass("hidden");
                            $btn.prop("disabled", true).html('<i class="fas fa-sync fa-spin"></i> Delete');

                            $.ajax({
                                url: url,
                                type: 'POST',
                                data: {
                                    __RequestVerificationToken: $('input[name="__RequestVerificationToken"]').val(),
                                    id: id
                                },
                                success: function (response) {
                                    if (response.success) {
                                        $.alert({
                                            title: 'Deleted!',
                                            content: response.message,
                                            type: 'red',
                                            icon: 'fas fa-trash'
                                        });

                                        $('#dataTable').DataTable().ajax.reload(null, false);
                                    } else {
                                        $.alert({
                                            title: 'Error!',
                                            content: response.message,
                                            type: 'red'
                                        });
                                    }
                                },
                                error: function (xhr, status, error) {
                                    console.error("Delete failed:", xhr.responseText);
                                    $.alert({
                                        title: 'Error!',
                                        content: 'Failed to delete the Agency.',
                                        type: 'red'
                                    });
                                    if (xhr.status === 401 || xhr.status === 403) {
                                        window.location.href = '/Account/Login';
                                    } else {
                                        $.alert({
                                            title: 'Error!',
                                            content: 'Unexpected error occurred.',
                                            type: 'red'
                                        });
                                    }
                                },
                                complete: function () {
                                    $spinner.addClass("hidden");
                                    // ✅ Re-enable button and restore text
                                    $btn.prop("disabled", false).html('<i class="fas fa-trash"></i> Delete');
                                }
                            });
                        }
                    },
                    cancel: function () {
                        // Do nothing
                    }
                }
            });
        }

    });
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
    // Handle click on "Select all" control
    $('#checkall').on('click', function () {
        // Get all rows with search applied
        var rows = table.rows({ 'search': 'applied' }).nodes();
        // Check/uncheck checkboxes for all rows in the table
        $('input[type="checkbox"]', rows).prop('checked', this.checked);
    });

    // Handle click on checkbox to set state of "Select all" control
    $('#dataTable tbody').on('change', 'input[type="checkbox"]', function () {
        // If checkbox is not checked
        if (!this.checked) {
            var el = $('#checkall').get(0);
            // If "Select all" control is checked and has 'indeterminate' property
            if (el && el.checked && ('indeterminate' in el)) {
                // Set visual state of "Select all" control
                // as 'indeterminate'
                el.indeterminate = true;
            }
        }
    });

    let askConfirmation = false;

    $('#checkboxes').on('submit', function (e) {
        var form = this;

        // Remove any previously appended hidden vendor inputs on re-submit
        $(form).find('input[type="hidden"][name="vendors"]').remove();

        // Iterate over all checkboxes in DataTables (including non-visible pages)
        table.$('input[type="checkbox"]').each(function () {
            if (!$.contains(document, this) && this.checked) {
                $(form).append(
                    $('<input>')
                        .attr('type', 'hidden')
                        .attr('name', this.name)
                        .val(this.value)
                );
            }
        });

        var checkboxes = table.$("input[type='checkbox'].vendors");
        var anyChecked = checkIfAnyChecked(checkboxes);

        if (!anyChecked) {
            e.preventDefault();
            $.alert({
                title: "Submit to Empanel",
                content: "Please select agency to empanel?",
                icon: 'fas fa-exclamation-triangle',
                type: 'green',
                closeIcon: true,
                buttons: {
                    cancel: {
                        text: "SELECT",
                        btnClass: 'btn-success'
                    }
                }
            });
        }
        else if (anyChecked && !askConfirmation) {
            e.preventDefault();
            $.confirm({
                title: "Confirm Submit to Empanel",
                content: '' +
                    '<div class="form-group mt-2">' +
                    '  <p class="mb-2">Are you sure you want to submit the selected agencies?</p>' +
                    '  <label for="jconfirm-remarks" class="form-label fw-bold">Remarks (optional)</label>' +
                    '  <textarea id="jconfirm-remarks" class="form-control" rows="2" maxlength="500" placeholder="Enter remarks..."></textarea>' +
                    '</div>',
                icon: 'fas fa fa-bookmark',
                type: 'green',
                closeIcon: true,
                buttons: {
                    confirm: {
                        text: "Submit",
                        btnClass: 'btn-success',
                        action: function () {
                            var remarksVal = this.$content.find('#jconfirm-remarks').val();
                            $('#empanel-remarks').val(remarksVal ? remarksVal.trim() : '');

                            askConfirmation = true;
                            $("body").addClass("submit-progress-bg");
                            setTimeout(function () {
                                $(".submit-progress").removeClass("hidden");
                            }, 1);

                            $(this).attr('disabled', 'disabled');
                            $(this).html("<i class='fas fa-sync fa-spin'></i> Submit to Empanel");

                            $('#checkboxes').submit();
                            $('html *').css('cursor', 'not-allowed');
                            $('html a *, html button *').attr('disabled', 'disabled');
                            $('html a *, html button *').css('pointer-events', 'none');
                            $('#empanel-vendors').attr('disabled', 'disabled');
                            $('#empanel-vendors').html("<i class='fas fa-sync fa-spin' aria-hidden='true'></i> Submit to Empanel");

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
                },
                onContentReady: function () {
                    this.$content.find('#jconfirm-remarks').trigger('focus');
                }
            });
        }
    });
});