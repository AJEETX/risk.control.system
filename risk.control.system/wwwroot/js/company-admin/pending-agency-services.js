var ALL_DISTRICTS = "All Districts";

$(document).ready(function () {
    function disableAllElements() {
        $('button, input[type="submit"], a').prop('disabled', true);
        $('a').addClass('disabled-anchor').on('click', function (e) {
            e.preventDefault(); // Prevent default action for anchor clicks
        });
    }

    // Utility function to show loading progress
    function showLoadingState(element, message, spinnerClass = 'fas fa-sync fa-spin') {
        $("body").addClass("submit-progress-bg");
        setTimeout(() => {
            $(".submit-progress").removeClass("hidden");
        }, 1);

        // Disable all buttons, inputs, and links
        $('button, input[type="submit"], a').prop('disabled', true).addClass('disabled-anchor');
        $('a.disabled-anchor').on('click', function (e) {
            e.preventDefault(); // Prevent default actions
        });

        if (element) {
            $(element).html(`<i class="${spinnerClass}"></i> ${message}`);
        }

        // Disable all elements inside an article section
        const article = document.getElementById("article");
        if (article) {
            const nodes = article.getElementsByTagName('*');
            Array.from(nodes).forEach(node => node.disabled = true);
        }
    }

    // Initialize DataTable
    const table = $("#dataTable").DataTable({
        ajax: {
            url: `/api/Company/AllServices/${$('#Id').val()}`,
            dataSrc: '',
            error: DataTableErrorHandler
        },
        order: [[10, 'desc'], [11, 'desc']],
        columnDefs: [
            { className: 'max-width-column-number', targets: 1 },
            { className: 'max-width-column-number', targets: 2 },
            { className: 'max-width-column-picodes', targets: 4 },
            { className: 'max-width-column-number', targets: 7 },
            { className: 'max-width-column-name', targets: 8 }
        ],
        fixedHeader: true,
        processing: true,
        paging: true,
        language: {
            loadingRecords: '&nbsp;',
            processing: '<i class="fas fa-sync fa-spin fa-4x fa-fw"></i><span class="sr-only">Loading...</span>'
        },
        columns: [
            { data: "id", visible: false },
            {
                data: "caseType",
                render: (data, type, row) => `<span title="${row.caseType}" data-bs-toggle="tooltip">${data}</span>`
            },
            {
                data: "serviceType",
                render: (data, type, row) => `<span title="${row.serviceType}" data-bs-toggle="tooltip">${data}</span>`
            },
            {
                data: "rate",
                render: (data, type, row) => `<span title="${row.rate}" data-bs-toggle="tooltip">${data}</span>`
            },
            {
                data: "district",
                mRender: (data, type, row) => {
                    const fullText = row.district || '';
                    if (fullText == ALL_DISTRICTS) {
                        return `<span title="${fullText}"> ${fullText} </span>`;
                    } else {
                        // try parse JSON
                        let display = '';
                        try {
                            let obj = JSON.parse(data);
                            // convert to "key: value" pairs without {}
                            display = Object.entries(obj)
                                .map(([k, v]) => `${k}: ${v}`)
                                .join(', ');
                        } catch {
                            display = data;
                        }

                        let encoded = $('<div/>').text(display).html();

                        return data.length > 50
                            ? `<div title="${encoded}"><small>${data.substring(0, 50)}...</small></div>`
                            : `<small>${encoded}</small>`;
                    }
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
                data: "updatedBy",
                render: (data, type, row) => `<span title="${row.updatedBy}" data-bs-toggle="tooltip">${data}</span>`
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
                defaultContent: '',
                visible: false,
                render: function (data, type, row) {
                    var buttons = "";
                    buttons += `<a data-id="${row.id}" class="btn btn-xs btn-warning"><i class="fas fa-edit"></i> Edit</a> &nbsp;`;
                    buttons += `
                        <button
                           class="btn btn-xs btn-danger js-delete"
                           data-id="${row.id}">
                           <i class="fa fa-trash"></i> Delete
                        </button>`;
                    return buttons;
                }
            },
            { data: "isUpdated", visible: false },
            { data: "lastModified", visible: false }
        ],
        "drawCallback": function (settings, start, end, max, total, pre) {
            // Reinitialize Bootstrap 5 tooltips
            var tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
            tooltipTriggerList.map(function (el) {
                return new bootstrap.Tooltip(el, {
                    html: true,
                    sanitize: false   // ⬅⬅⬅ THIS IS THE FIX
                });
            });
            $('[data-toggle="tooltip"]').tooltip({
                animated: 'fade',
                placement: 'bottom',
                html: true
            });
        }
    });

    // Highlight updated rows and optionally scroll into view
    table.on('draw', function () {
        table.rows().every(function () {
            const data = this.data();
            const rowNode = this.node();

            // Convert to lowercase for case-insensitive comparison
            const district = data.district ? data.district : '';

            if (district === ALL_DISTRICTS) {
                $(rowNode).find('td:nth-child(4)').addClass('text-light-green'); // Column index starts from 1
                $(rowNode).find('td:nth-child(5)').addClass('text-light-green'); // Column index starts from 1
                $(rowNode).find('td:nth-child(6)').addClass('text-light-green'); // Column index starts from 1
            } else {
                $(rowNode).find('td:nth-child(4)').removeClass('text-light-green');
                $(rowNode).find('td:nth-child(5)').removeClass('text-light-green');
                $(rowNode).find('td:nth-child(6)').removeClass('text-light-green');
            }

            if (data.isUpdated) {
                $(rowNode).addClass('highlight-new-user');

                setTimeout(() => {
                    $(rowNode).removeClass('highlight-new-user');
                }, 3000);
            }
        });
    });
});