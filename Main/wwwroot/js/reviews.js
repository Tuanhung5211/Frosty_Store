// Cơ chế đánh giá kiểu Steam: lọc, sắp xếp, biểu đồ và bỏ phiếu hữu ích.

function valueOf(id, fallback = 'all') {
    return document.getElementById(id)?.value || fallback;
}

export function initReviews() {
    const section = document.getElementById('reviews');
    if (!section) return;

    const cards = [...section.querySelectorAll('[data-review-card]')];
    if (!cards.length) return;

    const note = document.getElementById('reviewFilterNote');
    const graph = document.getElementById('reviewGraph');
    const graphBtn = document.getElementById('reviewGraphToggle');
    const yourLang = document.getElementById('reviewYourLang');
    const browseBtn = document.getElementById('browseReviewsBtn');
    const isEn = graphBtn?.textContent.includes('Show graph');

    function paintVotes() {
        cards.forEach(card => {
            const vote = card.dataset.userVote || '';
            card.querySelectorAll('[data-vote]').forEach(btn => {
                btn.classList.toggle('is-voted', btn.dataset.vote === vote);
            });
        });
    }

    function applyFilters() {
        const type = valueOf('reviewType');
        const purchase = valueOf('purchaseType');
        const language = valueOf('languageFilter');
        const dateRange = valueOf('dateRange');
        const playtime = valueOf('playtimeFilter');
        const order = valueOf('displayOrder', 'summary');

        let visible = 0;

        cards.forEach(card => {
            let ok = true;
            if (type !== 'all') ok = ok && card.dataset.positive === (type === 'positive' ? '1' : '0');
            if (purchase !== 'all') ok = ok && card.dataset.purchase === purchase;
            if (language !== 'all') ok = ok && card.dataset.language === language;
            if (dateRange === '30') ok = ok && Number(card.dataset.days || 0) <= 30;
            if (playtime === '10') ok = ok && Number(card.dataset.playtime || 0) >= 10;

            card.classList.toggle('hidden', !ok);
            if (ok) visible += 1;
        });

        ['helpful', 'recent'].forEach(column => {
            const list = section.querySelector(`[data-review-list="${column}"]`);
            if (!list) return;

            [...list.querySelectorAll('[data-review-card]')]
                .sort((a, b) => {
                    if (order === 'helpful') return Number(b.dataset.helpful) - Number(a.dataset.helpful);
                    if (order === 'funny') return Number(b.dataset.funny) - Number(a.dataset.funny);
                    if (order === 'recent') return Number(a.dataset.days) - Number(b.dataset.days);
                    return 0;
                })
                .forEach(card => list.appendChild(card));
        });

        if (note) {
            note.textContent = note.textContent.replace(/\d+\s*\/\s*\d+/, `${visible} / ${cards.length}`);
        }
    }

    ['reviewType', 'purchaseType', 'languageFilter', 'dateRange', 'playtimeFilter', 'displayOrder']
        .forEach(id => document.getElementById(id)?.addEventListener('change', applyFilters));

    yourLang?.addEventListener('change', () => {
        const language = document.getElementById('languageFilter');
        if (language) language.value = yourLang.checked ? 'vi' : 'all';
        applyFilters();
    });

    graphBtn?.addEventListener('click', () => {
        const hidden = graph?.classList.toggle('hidden');
        if (graphBtn) {
            graphBtn.textContent = hidden
                ? (isEn ? 'Show graph' : 'Hiện biểu đồ')
                : (isEn ? 'Hide graph' : 'Ẩn biểu đồ');
        }
    });

    browseBtn?.addEventListener('click', () => {
        const expanded = section.classList.toggle('expanded');
        browseBtn.textContent = expanded
            ? (isEn ? 'Show less' : 'Thu gọn')
            : (isEn ? 'Browse all reviews' : 'Xem tất cả đánh giá');
    });

    section.addEventListener('click', async event => {
        const btn = event.target.closest('[data-vote]');
        if (!btn) return;

        const card = btn.closest('[data-review-card]');
        if (!card) return;

        const type = btn.dataset.vote;
        if (type !== 'helpful' && type !== 'funny') return;

        const reviewId = Number(card.dataset.reviewId || 0);
        if (!reviewId) return;

        btn.disabled = true;

        try {
            const token = document.querySelector('#antiforgeryForm input[name="__RequestVerificationToken"]')?.value || '';
            const response = await fetch('/Review/VoteReview', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'RequestVerificationToken': token
                },
                body: JSON.stringify({ reviewId, voteType: type })
            });
            const data = await response.json().catch(() => ({}));

            if (!response.ok || !data.success) {
                window.frostyToast?.(data.message || 'Không thể bình chọn.', 'error');
                return;
            }

            const helpful = Number(data.helpfulCount || 0);
            const funny = Number(data.funnyCount || 0);
            card.dataset.helpful = String(helpful);
            card.dataset.funny = String(funny);
            card.dataset.userVote = data.vote || '';

            const hCount = card.querySelector('[data-helpful-count]');
            if (hCount) hCount.textContent = String(helpful);
            const fCount = card.querySelector('[data-funny-count]');
            if (fCount) fCount.textContent = String(funny);
            const hLabel = card.querySelector('[data-helpful-label]');
            if (hLabel) hLabel.textContent = String(helpful);

            paintVotes();
            applyFilters();
        } catch {
            window.frostyToast?.('Không thể bình chọn. Vui lòng thử lại.', 'error');
        } finally {
            btn.disabled = false;
        }
    });

    paintVotes();
    applyFilters();
}
