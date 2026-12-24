// ==========================================================
// find-doctor.js: صفحة البحث عن طبيب
// الفلترة والترتيب بيتم في السيرفر (PatientController.find_doctor)،
// والملف ده بس بيعمل حاجتين: يحدّث رقم السعر جنب الشريط، ويبعت الفورم تلقائي لما المستخدم يغيّر فلتر
// ==========================================================

document.addEventListener("DOMContentLoaded", function () {
    const form = document.querySelector(".find-form");
    if (!form) return;

    const price = document.getElementById("MaxPrice");
    const output = document.getElementById("price-output");

    // بنحوّل الأرقام اللاتينية لأرقام عربية عشان تطابق باقي الصفحة
    const toArabicDigits = function (value) {
        return String(value).replace(/\d/g, function (d) { return "٠١٢٣٤٥٦٧٨٩"[d]; });
    };

    // بيكتب الرقم الحالي للشريط جوه النص (الشكل جاي من data-template في الـ HTML)
    function showPrice() {
        if (!price || !output) return;
        const template = output.dataset.template || "٠ ج.م – {value} ج.م";
        output.textContent = template.replace("{value}", toArabicDigits(price.value));
    }

    if (price) {
        price.addEventListener("input", showPrice);
        showPrice();
    }

    // لما المستخدم يغيّر التخصص أو المنطقة أو الترتيب أو يسيب الشريط، الفورم بيتبعت للسيرفر ويرجع النتايج مفلترة
    ["Specialty", "Area", "SortBy", "MaxPrice"].forEach(function (id) {
        const field = document.getElementById(id);
        if (field) field.addEventListener("change", function () { form.requestSubmit(); });
    });
});
