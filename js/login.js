// ==========================================================
// login.js: السماح بإرسال نموذج تسجيل الدخول إلى AccountController
// ==========================================================

document.addEventListener("DOMContentLoaded", function () {
    const loginForm = document.querySelector(".auth-form");
    if (!loginForm) return;

    loginForm.addEventListener("submit", function (event) {
        if (!loginForm.checkValidity()) {
            event.preventDefault();
        }
    });
});