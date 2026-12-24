// ==========================================================
// otp.js: خانات رمز التحقق (٦ خانات) في صفحتي تفعيل البريد والتحقق بخطوتين
// ==========================================================

document.addEventListener("DOMContentLoaded", function () {
    const form = document.querySelector(".auth-form");
    const inputs = Array.from(document.querySelectorAll(".otp-input"));
    const codeField = document.getElementById("Code");

    if (!form || !codeField || !inputs.length) return;

    function updateCode() {
        codeField.value = inputs.map(function (input) { return input.value; }).join("");
    }

    inputs.forEach(function (input, index) {
        input.addEventListener("input", function () {
            input.setCustomValidity("");
            input.value = input.value.replace(/\D/g, "").slice(0, 1);
            updateCode();
            if (input.value && index < inputs.length - 1) {
                inputs[index + 1].focus();
            }
        });

        input.addEventListener("keydown", function (event) {
            if (event.key === "Backspace" && !input.value && index > 0) {
                inputs[index - 1].focus();
            }
        });

        input.addEventListener("paste", function (event) {
            event.preventDefault();
            const pasted = (event.clipboardData.getData("text") || "").replace(/\D/g, "");
            const digits = pasted.slice(0, inputs.length).split("");

            digits.forEach(function (digit, i) { inputs[i].value = digit; });
            updateCode();
            inputs[Math.min(digits.length, inputs.length - 1)].focus();
        });
    });

    form.addEventListener("submit", function (event) {
        updateCode();

        if (!form.checkValidity() || codeField.value.length < inputs.length) {
            event.preventDefault();
            if (codeField.value.length < inputs.length) {
                const firstEmpty = inputs[codeField.value.length];
                firstEmpty.setCustomValidity(form.dataset.incompleteMessage || "يرجى إدخال رمز التحقق كاملًا.");
                firstEmpty.reportValidity();
            }
        }
    });
});