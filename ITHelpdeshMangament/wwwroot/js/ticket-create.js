/* wwwroot/js/ticket-create.js
   Create Ticket page: submit lock + Knowledge Base suggestions.
   URLs come from data-* attributes on #createTicketForm (set in the view). */
(function () {
    'use strict';

    document.addEventListener('DOMContentLoaded', function () {
        var form = document.getElementById('createTicketForm');
        if (!form) return;

        initSubmitButton(form);
        initKnowledgeSuggestions(form);
    });

    /* ---------- Disable button after a valid submit ---------- */
    function initSubmitButton(form) {
        var button = document.getElementById('createButton');
        if (!button) return;

        form.addEventListener('submit', function () {
            if (window.jQuery && jQuery(form).valid && !jQuery(form).valid()) return;

            button.disabled = true;
            var text = button.querySelector('.btn-text');
            if (text) text.textContent = 'Creating...';
        });
    }

    /* ---------- Knowledge Base suggestions ---------- */
    function initKnowledgeSuggestions(form) {
        var searchUrl = form.dataset.suggestUrl;
        var articleUrl = form.dataset.articleUrl;

        var titleInput = document.getElementById('Title');
        var descriptionInput = document.getElementById('Description');
        var container = document.getElementById('knowledgeSuggestions');
        var list = document.getElementById('knowledgeSuggestionsList');

        if (!searchUrl || !articleUrl || !container || !list) return;

        var debounceTimer;
        var abortController;

        function hide() {
            container.hidden = true;
            list.innerHTML = '';
        }

        function buildItem(article) {
            var link = document.createElement('a');
            link.className = 'kb-suggest-item';
            link.target = '_blank';
            link.rel = 'noopener';
            link.href = articleUrl + '?id=' + encodeURIComponent(article.id);

            var body = document.createElement('div');
            body.className = 'kb-suggest-body';

            var category = document.createElement('span');
            category.className = 'kb-suggest-cat';
            category.textContent = article.categoryName || 'General';

            var title = document.createElement('strong');
            title.textContent = article.title;

            body.appendChild(category);
            body.appendChild(title);

            if (article.summary) {
                var summary = document.createElement('p');
                summary.textContent = article.summary;
                body.appendChild(summary);
            }

            var go = document.createElement('span');
            go.className = 'kb-suggest-go';
            go.textContent = 'Read';

            link.appendChild(body);
            link.appendChild(go);
            return link;
        }

        async function search() {
            var keyword = (
                (titleInput ? titleInput.value.trim() : '') + ' ' +
                (descriptionInput ? descriptionInput.value.trim() : '')
            ).trim();

            clearTimeout(debounceTimer);

            if (keyword.length < 5) {
                hide();
                return;
            }

            debounceTimer = setTimeout(async function () {
                if (abortController) abortController.abort();
                abortController = new AbortController();

                try {
                    var response = await fetch(searchUrl + '?keyword=' + encodeURIComponent(keyword), {
                        method: 'GET',
                        headers: { 'Accept': 'application/json' },
                        signal: abortController.signal
                    });

                    if (!response.ok) {
                        hide();
                        return;
                    }

                    var articles = await response.json();

                    if (!articles || articles.length === 0) {
                        hide();
                        return;
                    }

                    list.innerHTML = '';
                    articles.forEach(function (article) {
                        list.appendChild(buildItem(article));
                    });
                    container.hidden = false;
                } catch (error) {
                    if (error.name !== 'AbortError') hide();
                }
            }, 500);
        }

        if (titleInput) titleInput.addEventListener('input', search);
        if (descriptionInput) descriptionInput.addEventListener('input', search);
    }
})();