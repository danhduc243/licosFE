/**
 * Hạ tầng xử lý thông báo lỗi/thành công toàn cục.
 * Cung cấp cách thống nhất để hiển thị toast và modal xác nhận.
 */

window.showGlobalError = function (message) {
    const toastEl = document.getElementById('globalErrorToast');
    const toastBody = document.getElementById('globalErrorToastBody');
    if (toastEl && toastBody) {
        toastBody.innerHTML = message;
        const toast = new bootstrap.Toast(toastEl, { delay: 5000 });
        toast.show();
    } else {
        console.error("Không tìm thấy phần tử toast lỗi toàn cục:", message);
    }
};

window.showGlobalSuccess = function (message) {
    const toastEl = document.getElementById('globalSuccessToast');
    const toastBody = document.getElementById('globalSuccessToastBody');
    if (toastEl && toastBody) {
        toastBody.innerHTML = message;
        const toast = new bootstrap.Toast(toastEl, { delay: 3000 });
        toast.show();
    } else {
        console.log("Thành công:", message);
    }
};

/**
 * Hiển thị một Modal xác nhận toàn cục.
 * @param {string} title - Tiêu đề của modal.
 * @param {string} message - Nội dung tin nhắn (hỗ trợ HTML).
 * @param {object} options - Các tùy chọn bổ sung:
 *   - confirmText / confirmButtonText: Văn bản cho nút xác nhận (mặc định: "Xác nhận")
 *   - cancelText: Văn bản cho nút hủy (mặc định: "Hủy")
 *   - confirmButtonClass / confirmClass: Class CSS cho nút xác nhận (default: "btn-primary")
 *   - showIcon / icon: Hiện biểu tượng cảnh báo? (default: false)
 * @returns {Promise<boolean>} - Trả về true nếu người dùng nhấn xác nhận, false nếu hủy.
 */
window.showGlobalConfirm = function (title, message, options = {}) {
    return new Promise((resolve) => {
        const modalElement = document.getElementById('globalConfirmModal');
        if (!modalElement) {
            // Fallback nếu không tìm thấy modal trong DOM
            const confirmed = window.confirm(`${title}\n\n${message}`);
            resolve(confirmed);
            return;
        }

        const confirmModal = new bootstrap.Modal(modalElement);
        const titleEl = document.getElementById('globalConfirmTitle') || document.getElementById('globalConfirmModalLabel');
        const messageEl = document.getElementById('globalConfirmMessage');
        const submitBtn = document.getElementById('globalConfirmSubmitBtn');
        const cancelBtn = document.getElementById('globalConfirmCancelBtn');
        const iconContainer = document.getElementById('globalConfirmIconContainer');
        const iconSpan = document.getElementById('globalConfirmIcon');

        if (titleEl) titleEl.innerText = title;
        if (messageEl) messageEl.innerHTML = message;

        // Hỗ trợ đa dạng tên tham số cho tính linh hoạt
        const confirmBtnLabel = options.confirmText || options.confirmButtonText || "Xác nhận";
        const cancelBtnLabel = options.cancelText || "Hủy";
        const confirmBtnClass = options.confirmButtonClass || options.confirmClass || "btn-primary";
        const showIconValue = options.showIcon || options.icon;

        if (submitBtn) {
            submitBtn.innerText = confirmBtnLabel;
            // Áp dụng class mới (giữ lại các class cơ bản nếu cần, hoặc ghi đè)
            submitBtn.className = `btn ${confirmBtnClass}`;
        }
        if (cancelBtn) {
            cancelBtn.innerText = cancelBtnLabel;
        }

        if (iconContainer || iconSpan) {
            const shouldShow = !!showIconValue;
            
            if (iconContainer) {
                if (shouldShow) {
                    iconContainer.classList.remove('d-none');
                    iconContainer.style.display = ''; // Reset to default (flex/block)
                } else {
                    iconContainer.classList.add('d-none');
                    iconContainer.style.display = 'none';
                }
            }
            
            if (iconSpan) {
                if (shouldShow) {
                    iconSpan.classList.remove('d-none');
                    // Nếu icon là string (vd: 'warning'), cập nhật text content
                    if (typeof showIconValue === 'string' && showIconValue !== 'true') {
                        iconSpan.textContent = showIconValue;
                    }
                } else {
                    iconSpan.classList.add('d-none');
                }
            }
        }

        let isConfirmed = false;

        const onConfirm = () => {
            isConfirmed = true;
            confirmModal.hide();
        };

        const onCancel = () => {
            isConfirmed = false;
            confirmModal.hide();
        };

        if (submitBtn) submitBtn.addEventListener('click', onConfirm, { once: true });
        if (cancelBtn) cancelBtn.addEventListener('click', onCancel, { once: true });

        modalElement.addEventListener('hidden.bs.modal', () => {
            if (submitBtn) submitBtn.removeEventListener('click', onConfirm);
            if (cancelBtn) cancelBtn.removeEventListener('click', onCancel);
            resolve(isConfirmed);
        }, { once: true });

        confirmModal.show();
    });
};
