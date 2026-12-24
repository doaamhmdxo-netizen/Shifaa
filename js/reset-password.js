// ==========================================================
// reset-password.js: التأكد إن الكلمتين متطابقتين والسماح بالإرسال للخادم
// ==========================================================

document.addEventListener("DOMContentLoaded", function () {
    const form = document.querySelector(".auth-form");
    const newPassword = document.getElementById("NewPassword");
    const confirmPassword = document.getElementById("ConfirmPassword");

    if (!form || !newPassword || !confirmPassword) return;

    function clearMessage() {
        confirmPassword.setCustomValidity("");
    }

    newPassword.addEventListener("input", clearMessage);
    confirmPassword.addEventListener("input", clearMessage);

    form.addEventListener("submit", function (event) {
        clearMessage();

        if (!form.checkValidity()) {
            event.preventDefault();
            return;
        }

        if (newPassword.value !== confirmPassword.value) {
            event.preventDefault();
            confirmPassword.setCustomValidity(confirmPassword.dataset.mismatchMessage || "كلمتا المرور غير متطابقتين.");
            confirmPassword.reportValidity();
        }
    });
});