// Toast + AJAX actions cho Wishlist/Cart trên trang Detail.

export function showToast(message, type = 'success') {
    const host = document.getElementById('toastHost');
    if (!host || !message) return;

    const box = document.createElement('div');
    box.className = 'frosty-toast is-' + (type === 'error' ? 'error' : 'success');
    box.textContent = message;
    host.appendChild(box);

    requestAnimationFrame(() => box.classList.add('is-visible'));
    setTimeout(() => {
        box.classList.remove('is-visible');
        setTimeout(() => box.remove(), 300);
    }, 3200);
}

function updateBadge(id, value) {
    const el = document.getElementById(id);
    if (el && typeof value === 'number') el.textContent = String(value);
}

function requestToken() {
    return document.querySelector('#antiforgeryForm input[name="__RequestVerificationToken"]')?.value || '';
}

async function postJson(url, body) {
    const res = await fetch(url, {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'RequestVerificationToken': requestToken()
        },
        body: JSON.stringify(body)
    });
    const data = await res.json().catch(() => ({}));
    if (!res.ok || !data.success) {
        const error = new Error(data.message || 'Yêu cầu không thành công.');
        error.loginUrl = data.loginUrl || '';
        throw error;
    }
    return data;
}

export function initProductActions() {
    document.querySelectorAll('[data-wishlist-add]').forEach(button => {
        button.addEventListener('click', async () => {
            const gameId = Number(button.dataset.gameId);
            if (!gameId) return;
            try {
                const data = await postJson('/Wishlist/AddAjax', { gameId });
                updateBadge('wishlistCount', data.count);
                showToast(window.frostyStrings?.addedWishlist || data.message, 'success');
            } catch (err) {
                if (err.loginUrl) {
                    window.location.href = err.loginUrl;
                    return;
                }
                showToast(err.message, 'error');
            }
        });
    });

    const addedModal = document.getElementById('addedCartModal');
    document.getElementById('addedCartClose')?.addEventListener('click', () => addedModal?.close());
    document.getElementById('addedCartContinue')?.addEventListener('click', () => addedModal?.close());

    document.addEventListener('click', async (event) => {
        const button = event.target.closest('[data-cart-add]');
        if (!button) return;

        const gameId = Number(button.dataset.gameId);
        if (!gameId || button.disabled) return;
        button.disabled = true;
        try {
            const data = await postJson('/Cart/AddAjax', { gameId });
            // data.count = tổng số lượng; dùng cho badge header.
            updateBadge('cartCount', data.count);

            if (addedModal && typeof addedModal.showModal === 'function') {
                const titleEl = document.getElementById('addedCartTitle');
                const imgEl = document.getElementById('addedCartImg');
                const priceEl = document.getElementById('addedCartPrice');
                const totalEl = document.getElementById('addedCartTotalCount');
                const viewEl = document.getElementById('addedCartViewCount');

                const pageTitle = button.dataset.title || document.querySelector('.steam-detail h1')?.textContent?.trim();
                const pageImg = button.dataset.image || document.querySelector('.steam-detail aside img')?.getAttribute('src');
                const pagePrice = button.dataset.price;

                if (titleEl) titleEl.textContent = pageTitle || window.frostyStrings?.addedCart || 'Đã thêm vào giỏ hàng';
                if (imgEl && pageImg) {
                    imgEl.src = pageImg;
                    imgEl.classList.remove('hidden');
                } else if (imgEl) {
                    imgEl.classList.add('hidden');
                }
                if (priceEl) priceEl.textContent = pagePrice ? formatCartMoney(pagePrice) : '';
                if (totalEl) totalEl.textContent = String(data.count ?? 0);
                if (viewEl) viewEl.textContent = String(data.count ?? 0);
                addedModal.showModal();
            } else {
                showToast(window.frostyStrings?.addedCart || data.message, 'success');
            }
        } catch (err) {
            if (err.loginUrl) {
                window.location.href = err.loginUrl;
                return;
            }
            showToast(err.message, 'error');
        } finally {
            button.disabled = false;
        }
    });
}

function formatCartMoney(value) {
    return Number(value || 0).toLocaleString('vi-VN') + 'đ';
}

/** Đồng bộ badge, tổng tiền, số game và payload đặt hàng sau khi xóa/sửa giỏ. */
function syncCartUi(data) {
    updateBadge('cartCount', data.count);

    const rows = [...document.querySelectorAll('[data-cart-row]')];
    const gameCount = rows.length;
    ['cartGamesCount', 'cartSummaryCount'].forEach(id => {
        const el = document.getElementById(id);
        if (el) el.textContent = String(gameCount);
    });

    ['cartTotal', 'cartSummarySubtotal'].forEach(id => {
        const el = document.getElementById(id);
        if (el) el.textContent = formatCartMoney(data.total);
    });

    const checkout = document.getElementById('cartCheckoutBtn');
    if (checkout) {
        checkout.dataset.gameIds = rows.map(row => row.dataset.gameId).join(',');
        checkout.dataset.quantities = JSON.stringify(Object.fromEntries(
            rows.map(row => [row.dataset.gameId, Number(row.querySelector('[data-qty]')?.textContent || 1)])));
        checkout.dataset.gamePrice = String(data.total);
        checkout.dataset.gameTitle = `Thanh toán giỏ hàng (${gameCount} game)`;
        if (gameCount === 0) {
            checkout.disabled = true;
            checkout.textContent = window.frostyStrings?.cartEmpty || 'Giỏ hàng trống';
        }
    }
}

/** Xóa / đổi số lượng trên trang giỏ hàng Frosty mà không reload trang. */
export function initCartActions() {
    if (!document.getElementById('cartItems')) return;

    document.querySelectorAll('[data-cart-remove]').forEach(button => {
        button.addEventListener('click', async () => {
            const row = button.closest('[data-cart-row]');
            if (!row) return;
            try {
                const data = await postJson('/Cart/RemoveAjax', {
                    cartItemId: Number(button.dataset.cartItemId),
                    gameId: Number(row.dataset.dbGameId || 0)
                });
                row.remove();
                syncCartUi(data);
                showToast(window.frostyStrings?.cartRemoved || data.message, 'success');
            } catch (err) {
                showToast(err.message, 'error');
            }
        });
    });

    document.querySelectorAll('[data-cart-qty]').forEach(button => {
        button.addEventListener('click', async () => {
            const row = button.closest('[data-cart-row]');
            if (!row) return;

            const qtyEl = row.querySelector('[data-qty]');
            const next = Math.min(10, Math.max(1, Number(qtyEl?.textContent || 1) + Number(button.dataset.delta)));
            try {
                const data = await postJson('/Cart/UpdateQuantityAjax', {
                    cartItemId: Number(row.dataset.cartItemId),
                    gameId: Number(row.dataset.dbGameId || 0),
                    quantity: next
                });
                if (qtyEl) qtyEl.textContent = String(data.quantity);
                const lineTotal = row.querySelector('[data-line-total]');
                if (lineTotal) {
                    lineTotal.textContent = formatCartMoney(Number(row.dataset.unitPrice) * data.quantity);
                }
                syncCartUi(data);
                showToast(window.frostyStrings?.cartQtyUpdated || data.message, 'success');
            } catch (err) {
                showToast(err.message, 'error');
            }
        });
    });
}
