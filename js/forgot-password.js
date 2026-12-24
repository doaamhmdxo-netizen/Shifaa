// ==========================================================
// forgot-password.js: السماح بإرسال نموذج استعادة كلمة المرور إلى السيرفر
// ==========================================================

document.addEventListener("DOMContentLoaded", function () {
    const forgotForm = document.querySelector(".auth-form");
    if (!forgotForm) return;

    forgotForm.addEventListener("submit", function (event) {
        if (!forgotForm.checkValidity()) {
            event.preventDefault();
        }
    });
});