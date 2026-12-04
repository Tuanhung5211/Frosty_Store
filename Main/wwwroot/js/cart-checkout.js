// Thanh toán ngay trên trang giỏ hàng (không popup).

const strings = window.frostyStrings || {};

function money(value) {
    return Number(value || 0).toLocaleString('vi-VN') + 'đ';
}

function csrfToken() {
    return document.querySelector('#antiforgeryForm input[name="__RequestVerificationToken"]')?.value || '';
}

function goToLogin() {
    const returnUrl = encodeURIComponent(window.location.pathname + window.location.search);
    window.location.href = `/Auth/Login?returnUrl=${returnUrl}`;
}

export function initCartCheckout() {
    const button = document.getElementById('cartCheckoutBtn');
    if (!button) return;

    const errorBox = document.getElementById('cartCheckoutError');
    const paymentOptions = document.getElementById('cartPaymentOptions');
    const qrArea = document.getElementById('cartQrArea');
    const qrImage = document.getElementById('cartOrderQr');
    const orderCode = document.getElementById('cartOrderCode');
    const orderAmount = document.getElementById('cartOrderAmount');
    const checkButton = document.getElementById('cartCheckPaymentBtn');
    const paymentResult = document.getElementById('cartPaymentResult');
    const useWalletBox = document.getElementById('cartUseWallet');
    const idempotencyKey = (window.crypto?.randomUUID?.()
        || 'idem-' + Date.now() + '-' + Math.random().toString(16).slice(2));

    function showError(message) {
        if (!errorBox) return;
        errorBox.textContent = message || 'Có lỗi xảy ra. Vui lòng thử lại.';
        errorBox.classList.remove('hidden');
    }

    function clearError() {
        errorBox?.classList.add('hidden');
        if (errorBox) errorBox.textContent = '';
    }

    button.addEventListener('click', async () => {
        clearError();

        const terms = document.getElementById('cartAgreeTerms');
        if (terms && !terms.checked) {
            showError('Vui lòng đồng ý với Điều khoản dịch vụ và Chính sách hoàn tiền.');
            return;
        }

        const rows = [...document.querySelectorAll('[data-cart-row]')];
        const gameIds = rows.map(row => row.dataset.gameId).filter(Boolean);
        if (gameIds.length === 0) {
            showError('Giỏ hàng đang trống.');
            return;
        }

        const payment = document.querySelector('input[name="CartPaymentMethod"]:checked')?.value || 'vietqr';
        const useWallet = payment === 'vietqr' && !!useWalletBox?.checked;
        button.disabled = true;
        const originalText = button.textContent;
        button.textContent = 'ĐANG XỬ LÝ...';

        try {
            const response = await fetch('/Home/DatHang', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'RequestVerificationToken': csrfToken()
                },
                body: JSON.stringify({
                    GameId: gameIds[0],
                    GameIds: gameIds,
                    PaymentMethod: payment,
                    UseWallet: useWallet,
                    IdempotencyKey: idempotencyKey,
                    AcceptTerms: terms ? terms.checked : false
                })
            });
            const result = await response.json().catch(() => ({}));

            if (response.status === 401) {
                goToLogin();
                return;
            }

            if (!response.ok || !result.success) {
                showError(result.message || 'Không thể tạo đơn hàng.');
                return;
            }

            if (result.walletPaid) {
                window.frostyToast?.(result.message || strings.walletPaidSuccess || 'Thanh toán bằng ví thành công!', 'success');
                setTimeout(() => { window.location.href = result.receiptUrl || '/Library'; }, 800);
                return;
            }

            paymentOptions?.classList.add('hidden');
            button.classList.add('hidden');
            if (qrImage) qrImage.src = result.qrUrl || '';
            if (orderCode) orderCode.textContent = result.orderCode || '';
            if (orderAmount) orderAmount.textContent = money(result.amount);
            const walletNote = document.getElementById('cartWalletNote');
            if (walletNote) {
                if (Number(result.walletApplied || 0) > 0) {
                    walletNote.textContent = `Đã trừ ${money(result.walletApplied)} từ ví; còn lại ${money(result.amount)} thanh toán QR.`;
                    walletNote.classList.remove('hidden');
                } else {
                    walletNote.textContent = '';
                    walletNote.classList.add('hidden');
                }
            }
            qrArea?.classList.remove('hidden');
            window.frostyToast?.(strings.orderCreated || 'Đơn hàng đã tạo. Vui lòng quét mã VietQR.', 'success');
        } catch {
            showError('Không thể kết nối máy chủ.');
        } finally {
            button.disabled = false;
            button.textContent = originalText;
        }
    });

    checkButton?.addEventListener('click', async () => {
        clearError();
        const code = orderCode?.textContent?.trim();
        if (!code || code === 'FS-xxxxxx') {
            showError('Chưa có mã đơn hàng hợp lệ.');
            return;
        }

        checkButton.disabled = true;
        const originalText = checkButton.textContent;
        checkButton.textContent = 'ĐANG KIỂM TRA...';

        try {
            const response = await fetch('/Home/CheckPayment?orderCode=' + encodeURIComponent(code), {
                method: 'POST',
                headers: { 'RequestVerificationToken': csrfToken() }
            });
            const data = await response.json().catch(() => ({}));

            if (!response.ok || !data.success) {
                showError(data.message || 'Không thể xác nhận thanh toán.');
                return;
            }

            if (paymentResult) {
                paymentResult.textContent = data.message;
                paymentResult.classList.remove('hidden');
            }
            window.frostyToast?.(strings.paymentSuccess || data.message, 'success');
            checkButton.textContent = strings.confirmed || 'ĐÃ XÁC NHẬN ✓';
            setTimeout(() => { window.location.href = data.receiptUrl || '/Library'; }, 800);
        } catch {
            showError('Không thể kết nối máy chủ.');
        } finally {
            checkButton.disabled = false;
            checkButton.textContent = originalText;
        }
    });

}
