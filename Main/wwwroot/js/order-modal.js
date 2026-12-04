// "Mua ngay" = thêm game vào giỏ rồi mở trang giỏ hàng riêng.
// Không dùng popup/order form nữa; giỏ hàng và wishlist là trang đầy đủ.

const strings = window.frostyStrings || {};

function goToLogin() {
    const returnUrl = encodeURIComponent(window.location.pathname + window.location.search);
    window.location.href = `/Auth/Login?returnUrl=${returnUrl}`;
}

export function initOrderModal() {
    document.addEventListener('click', async event => {
        const button = event.target.closest('[data-buy-now]');
        if (!button) return;

        event.preventDefault();

        if (!strings.isAuthenticated) {
            goToLogin();
            return;
        }

        const gameId = Number(button.dataset.gameId);
        if (!gameId) {
            window.frostyToast?.('Không tìm thấy game.', 'error');
            return;
        }

        button.disabled = true;

        try {
            const response = await fetch('/Cart/AddAjax', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'RequestVerificationToken': document.querySelector('#antiforgeryForm input[name="__RequestVerificationToken"]')?.value || ''
                },
                body: JSON.stringify({ gameId })
            });
            const data = await response.json().catch(() => ({}));

            if (response.status === 401) {
                goToLogin();
                return;
            }

            if (!response.ok || !data.success) {
                window.frostyToast?.(data.message || 'Không thể thêm game vào giỏ hàng.', 'error');
                return;
            }

            window.location.href = '/Home/Cart';
        } catch {
            window.frostyToast?.('Không thể kết nối máy chủ.', 'error');
        } finally {
            button.disabled = false;
        }
    });
}
