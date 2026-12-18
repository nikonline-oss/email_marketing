document.addEventListener('DOMContentLoaded', function () {
    function reindexRows(container) {
        container.querySelectorAll('.repeat-row').forEach(function (row, index) {
            row.querySelectorAll('input, select, textarea').forEach(function (element) {
                if (element.name) {
                    element.name = element.name.replace(/\[\d+\]/, '[' + index + ']');
                }
            });
        });
    }

    document.addEventListener('click', function (event) {
        var addButton = event.target.closest('[data-add-row]');
        if (addButton) {
            var container = document.getElementById(addButton.dataset.addRow);
            var template = document.getElementById(addButton.dataset.rowTemplate);
            if (!container || !template) {
                return;
            }

            var index = container.querySelectorAll('.repeat-row').length;
            container.insertAdjacentHTML(
                'beforeend',
                template.innerHTML.replaceAll('__index__', index));

            var inputs = container.querySelectorAll('.repeat-row:last-child input, .repeat-row:last-child select');
            if (inputs.length > 0) {
                inputs[0].focus();
            }

            return;
        }

        var removeButton = event.target.closest('.js-remove-row');
        if (removeButton) {
            var repeatRow = removeButton.closest('.repeat-row');
            if (!repeatRow) {
                return;
            }

            var parent = repeatRow.parentElement;
            repeatRow.remove();
            reindexRows(parent);
        }
    });

    document.querySelectorAll('textarea[data-html-preview]').forEach(function (textarea) {
        var frame = document.getElementById(textarea.dataset.htmlPreview);
        if (!frame) {
            return;
        }

        var section = textarea.closest('.preview-section');

        function updatePreview() {
            frame.srcdoc = textarea.value;
            if (section) {
                section.hidden = textarea.value.trim().length === 0;
            }
        }

        textarea.addEventListener('input', updatePreview);
        updatePreview();
    });

    document.querySelectorAll('form[data-confirm]').forEach(function (form) {
        form.addEventListener('submit', function (event) {
            if (!window.confirm(form.dataset.confirm)) {
                event.preventDefault();
            }
        });
    });

    function applySegmentKind() {
        var kindInput = document.getElementById('segment-kind');
        if (!kindInput) {
            return;
        }

        document.querySelectorAll('[data-segment-kind]').forEach(function (section) {
            section.hidden = section.dataset.segmentKind !== kindInput.value;
        });
    }

    var segmentKind = document.getElementById('segment-kind');
    if (segmentKind) {
        segmentKind.addEventListener('change', applySegmentKind);
        applySegmentKind();
    }

    document.querySelectorAll('[data-filter-table]').forEach(function (input) {
        var table = document.querySelector(input.dataset.filterTable);
        if (!table) {
            return;
        }

        input.addEventListener('input', function () {
            var query = input.value.trim().toLowerCase();
            table.querySelectorAll('tbody tr').forEach(function (row) {
                row.hidden = query.length > 0 && !row.textContent.toLowerCase().includes(query);
            });
        });
    });
});
