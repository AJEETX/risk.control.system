$(document).ready(function () {
    var table = $("#dataTable").DataTable({
        ajax: {
            url: '/api/Company/GetAllEmpanelledAgencies',
            dataSrc: '',
            error: DataTableErrorHandler
        },
        columnDefs: [
            {
                className: 'max-width-column-name', // Apply the CSS class,
                targets: 2                      // Index of the column to style
            },
            {
                className: 'max-width-column', // Apply the CSS class,
                targets: 3                      // Index of the column to style
            },
            {
                className: 'max-width-column-name', // Apply the CSS class,
                targets: 9                      // Index of the column to style
            },
            {
                className: 'max-width-column-name', // Apply the CSS class,
                targets: 10                      // Index of the column to style
            }],
        order: [[11, 'desc']], // Sort by `isUpdated` and `lastModified`,
        fixedHeader: true,
        processing: true,
        paging: true,
        language: {
            loadingRecords: '&nbsp;',
            processing: '<i class="fas fa-sync fa-spin fa-4x fa-fw"></i><span class="sr-only">Loading...</span>'
        },
        columns: [
            {
                "sDefaultContent": "",
                "bSortable": false,
                "mRender": function (data, type, row) {
                    if (row.caseCount > 0) {
                        return "<span class='i-grey'><i class='fa fa-times-circle' data-bs-toggle='tooltip' title='Contains Active Case(s)'></i></span>";
                    } else {
                        var img = '<input title="select to depanel" data-bs-toggle="tooltip" class="vendors" name="vendors" type="checkbox" id="' + row.id + '"  value="' + row.id + '"  />';
                        return img;
                    }                }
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
                "bSortable": false,
                "mRender": function (data, type, row) {
                    var img = '';
                    for (var i = 1; i <= 5; i++) {
                        img += '<img id="' + i + '" src="/img/StarFade.gif" class="rating" vendorId="' + row.id + '"/>';
                    }
                    img +=
                        ' <span class="badge badge-light" ' +
                        'data-bs-toggle="tooltip" data-bs-html="true" ' +
                        'title="(Total users rated)<sup>star ratings</sup>"> (' + row.rateCount + ')</span>';

                    if (row.rateCount && row.rateCount > 0) {
                        var averageRating = row.rateTotal / row.rateCount;
                        img += '<span class="avr"><sup>' + averageRating + '</sup></span>';
                    }
                    img += '</span>';
                    img += '<br /> <span class="result"  data-toggle="tooltip"></span>';

                    return '<span title="' + row.name + '" data-bs-toggle="tooltip" class="blue">' + data + '</span>' + '<br /> ' + img;
                }
            },
            {
                "data": "address",
                "bSortable": false,
                "mRender": function (data, type, row) {
                    return '<span title="' + data + '" data-bs-toggle="tooltip">' + data + '</span>'
                }
            },
            {
                "data": "district",
                "mRender": function (data, type, row) {
                    return '<span title="' + data + '" data-bs-toggle="tooltip">' + data + '</span>'
                }
            },
            {
                "data": "stateCode",
                "mRender": function (data, type, row) {
                    return '<span title="' + row.state + '" data-bs-toggle="tooltip">' + data + '</span>'
                }
            },
            {
                "data": "countryCode",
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
                "data": "caseCount",
                "mRender": function (data, type, row) {
                    return '<span title="Total number of current cases = ' + row.caseCount + '" data-bs-toggle="tooltip">' + data + '</span>';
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
                "data": "isUpdated",
                "bVisible": false
            },
            {
                "data": "lastModified",
                bVisible: false
            },
            {
                "name": "actions",
                "data": null,            // Add this: tells DT there is no field in the JSON for this
                "defaultContent": "",    // Add this: prevents the 'Requested unknown parameter' error
                "bSortable": false,
                "mRender": function (data, type, row) {
                    var buttons = "";
                    buttons += `<a data-id="${row.id}" class="btn btn-xs btn-warning"><i class="fas fa-edit"></i> Edit</a>`;

                    return buttons;
                }
            }
        ],
        "rowCallback": function (row, data, index) {
            if (data.active == 1) {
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

        const url = `/ActiveAgency/Profile/${encodeURIComponent(id)}`;

        setTimeout(() => {
            window.location.href = url;
        }, 1000);
    }
    function showSpinnerOnButton(selector, spinnerText) {
        $(selector).html(`<i class='fas fa-sync fa-spin'></i> ${spinnerText}`);
    }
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

    table.on('draw', function () {
        // Loop through each row of the table after it has been redrawn
        $("#dataTable > tbody > tr").each(function () {
            var av = parseFloat($(this).find("span.avr").text()); // Get the average rating
            if (!isNaN(av) && av > 0) {  // Ensure it's a valid rating
                var stars = $(this).find("img.rating");  // Get all star images in the row

                // Loop through each star and highlight them based on the average rating
                stars.each(function (index) {
                    var star = $(this);
                    if (index < Math.floor(av)) {  // Fully filled stars
                        star.attr("src", "/img/FilledStar.jpeg");
                    } else if (index === Math.floor(av) && av % 1 !== 0) {  // Handle half-filled stars
                        star.attr("src", "/imgHalfStar.jpeg");  // You need a half-star image
                    } else {
                        star.attr("src", "/img/StarFade.gif");  // Faded stars
                    }
                });
            }
        });
    });
    function getCheckedVendorValues() {
        var values = new Set();

        if (typeof table !== 'undefined' && table) {
            table.$("input[type='checkbox'].vendors:checked").each(function () {
                if (this.value) {
                    values.add(this.value);
                }
            });
        }

        $("#dataTable input[type='checkbox'].vendors:checked").each(function () {
            if (this.value) {
                values.add(this.value);
            }
        });

        return Array.from(values);
    }

    let askConfirmation = false;
    $('#checkboxes').on('submit', function (e) {
        var form = this;
        var checkedValues = getCheckedVendorValues();

        if (checkedValues.length === 0) {
            e.preventDefault();
            $.alert({
                title: "Depanel Agency !!!",
                content: "Please select agency to depanel?",
                icon: 'fas fa-exclamation-triangle',
                type: 'orange',
                closeIcon: true,
                buttons: {
                    cancel: {
                        text: "SELECT",
                        btnClass: 'btn-warning'
                    }
                }
            });
            return;
        }

        if (!askConfirmation) {
            e.preventDefault();
            $.confirm({
                title: "Confirm Agency Depanel",
                content: function () {
                    return '' +
                        '<div class="mb-2">Are you sure you want to depanel the selected agencies?</div>' +
                        '<div class="form-group mb-0">' +
                        '<label for="depanelRemarks" class="form-label small font-weight-bold">Remarks <span class="text-danger">*</span></label>' +
                        '<textarea id="depanelRemarks" class="form-control" rows="3" maxlength="500" placeholder="Enter reason / remarks for depaneling..."></textarea>' +
                        '<div id="depanelRemarksError" class="text-danger small mt-1 d-none">Please enter remarks before submitting.</div>' +
                        '</div>';
                },
                icon: 'fas fa-hand-pointer',
                type: 'orange',
                closeIcon: true,
                buttons: {
                    confirm: {
                        text: "Depanel",
                        btnClass: 'btn-warning',
                        action: function () {
                            var remarksVal = (this.$content.find('#depanelRemarks').val() || '').trim();
                            var $error = this.$content.find('#depanelRemarksError');
                            var $textarea = this.$content.find('#depanelRemarks');
                            if (!remarksVal) {
                                $textarea.addClass('is-invalid');
                                $error.removeClass('d-none');
                                $textarea.focus();
                                return false;
                            }

                            $textarea.removeClass('is-invalid');
                            $error.addClass('d-none');

                            askConfirmation = true;
                            $('#remarks').val(remarksVal);

                            // Serialize every selected vendor ID into hidden inputs inside <form>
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

                            $('html *').css('cursor', 'not-allowed');
                            $('html a *, html button *').css('pointer-events', 'none');
                            $('#empanel-vendors').attr('disabled', 'disabled');
                            $('#empanel-vendors').html("<i class='fas fa-sync fa-spin' aria-hidden='true'></i> Depanel");

                            var article = document.getElementById("article");
                            if (article) {
                                var nodes = article.querySelectorAll('button, a, select, textarea, input:not([type="hidden"])');
                                for (var i = 0; i < nodes.length; i++) {
                                    nodes[i].disabled = true;
                                }
                            }

                            form.submit();
                        }
                    },
                    cancel: {
                        text: "Cancel",
                        btnClass: 'btn-default',
                        action: function () {
                            $('#remarks').val('');
                        }
                    }
                },
                onContentReady: function () {
                    this.$content.find('#depanelRemarks').trigger('focus');
                    var $textarea = this.$content.find('#depanelRemarks');
                    var $error = this.$content.find('#depanelRemarksError');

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
