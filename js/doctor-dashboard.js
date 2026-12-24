// ==========================================================
// doctor-dashboard.js: تفاعل لوحة الطبيب (تصفية المواعيد، الروشتات، والمحادثة)
// ==========================================================

document.addEventListener("DOMContentLoaded", function () {
    const dayTabs = Array.from(document.querySelectorAll(".day-tab"));
    const showAllDaysBtn = document.getElementById("doctor-show-all-days");
    const searchInput = document.getElementById("doctor-appt-search");
    const statusSelect = document.getElementById("doctor-appt-status");
    const rows = Array.from(document.querySelectorAll("#doctor-appointments-body tr[data-status]"));

    let selectedDate = "";

    function applyFilters() {
        const query = (searchInput?.value || "").trim().toLowerCase();
        const status = statusSelect?.value || "all";

        rows.forEach(function (row) {
            const patient = (row.dataset.patient || "").toLowerCase();
            const rowStatus = row.dataset.status || "";
            const rowDate = row.dataset.date || "";

            const matchSearch = !query || patient.includes(query);
            const matchStatus = status === "all" || rowStatus === status;
            const matchDate = !selectedDate || rowDate === selectedDate;

            row.hidden = !(matchSearch && matchStatus && matchDate);
        });
    }

    dayTabs.forEach(function (tab) {
        tab.addEventListener("click", function () {
            const clickedDate = tab.dataset.date || "";
            selectedDate = selectedDate === clickedDate ? "" : clickedDate;

            dayTabs.forEach(function (other) {
                const isSelected = selectedDate !== "" && other.dataset.date === selectedDate;
                other.classList.toggle("is-active", isSelected);
                other.setAttribute("aria-pressed", String(isSelected));
            });

            applyFilters();
        });
    });

    if (showAllDaysBtn) {
        showAllDaysBtn.addEventListener("click", function () {
            selectedDate = "";
            dayTabs.forEach(function (other) {
                other.classList.remove("is-active");
                other.setAttribute("aria-pressed", "false");
            });
            if (searchInput) searchInput.value = "";
            if (statusSelect) statusSelect.value = "all";
            applyFilters();
        });
    }

    if (searchInput) searchInput.addEventListener("input", applyFilters);
    if (statusSelect) statusSelect.addEventListener("change", applyFilters);

    // مزامنة اسم المريض المخفي عند اختيار مريض من القائمة المنسدلة للروشتة
    const rxSelect = document.getElementById("PrescriptionPatientSelect");
    const rxHiddenName = document.getElementById("PrescriptionPatientName");
    if (rxSelect && rxHiddenName) {
        rxSelect.addEventListener("change", function () {
            const option = rxSelect.options[rxSelect.selectedIndex];
            rxHiddenName.value = rxSelect.value ? (option?.textContent?.trim() || "") : "";
        });
    }

    // أزرار "إصدار روشتة" السريعة: تبدّل لتبويب الروشتات وتختار المريض
    document.querySelectorAll(".js-prepare-rx").forEach(function (btn) {
        btn.addEventListener("click", function () {
            const pid = btn.dataset.patientId || "";
            const pname = btn.dataset.patientName || "";
            if (rxSelect && pid) {
                rxSelect.value = pid;
                if (rxHiddenName) rxHiddenName.value = pname;
            }
            if (window.ShifaaTabs?.activate) {
                window.ShifaaTabs.activate("prescriptions");
            }
            document.getElementById("PrescriptionDetails")?.focus();
        });
    });

    // أزرار "محادثة" السريعة: تفتح تبويب المحادثات على المريض المختار
    document.querySelectorAll(".js-open-doctor-chat").forEach(function (btn) {
        btn.addEventListener("click", function () {
            const peerId = btn.dataset.peerId;
            if (window.ShifaaChat?.openPeer) {
                window.ShifaaChat.openPeer(peerId);
            } else if (window.ShifaaTabs?.activate) {
                window.ShifaaTabs.activate("chats");
            }
        });
    });

    // نافذة عرض الملف الطبي للمريض في لوحة الطبيب
    const medModal = document.getElementById("doctor-medical-modal");
    const medTitle = document.getElementById("doctor-medical-modal-title");
    const medBody = document.getElementById("doctor-medical-modal-body");
    const medClose = document.getElementById("doctor-medical-modal-close");

    function closeMedModal() {
        if (!medModal) return;
        medModal.hidden = true;
        medModal.style.display = "none";
    }

    if (medClose) medClose.addEventListener("click", closeMedModal);
    if (medModal) {
        medModal.addEventListener("click", function (e) {
            if (e.target === medModal) closeMedModal();
        });
    }

    document.querySelectorAll(".js-view-medical-record").forEach(function (btn) {
        btn.addEventListener("click", function () {
            if (!medModal || !medBody || !medTitle) return;
            const patientName = btn.dataset.patientName || "المريض";
            medTitle.textContent = "الملف الطبي — " + patientName;

            let data = null;
            try {
                data = btn.dataset.medicalJson ? JSON.parse(btn.dataset.medicalJson) : null;
            } catch (_) {
                data = null;
            }

            if (!data) {
                medBody.innerHTML = '<div class="info-box">لم يقم هذا المريض بإضافة بيانات ملفه الطبي بعد.</div>';
            } else {
                const items = [
                    ["فصيلة الدم", data.bloodType || "غير مسجل"],
                    ["الطول / الوزن", (data.heightCm != null ? data.heightCm + " سم" : "—") + " / " + (data.weightKg != null ? data.weightKg + " كجم" : "—")],
                    ["ضغط الدم / النبض", (data.bp || "—") + " / " + (data.heartRateBpm != null ? data.heartRateBpm + " نبضة/د" : "—")],
                    ["الحرارة / الأكسجين / السكر", (data.tempC != null ? data.tempC + "°C" : "—") + " · " + (data.spo2 != null ? data.spo2 + "%" : "—") + " · " + (data.glucose != null ? data.glucose + " mg/dL" : "—")],
                    ["تاريخ آخر قياس", data.measurementDate || "غير مسجل"],
                    ["الحساسية", data.allergies || "لا يوجد مسجل"],
                    ["الأمراض المزمنة", data.chronicConditions || "لا يوجد مسجل"],
                    ["الأدوية الحالية", data.currentMedications || "لا يوجد مسجل"],
                    ["العمليات الجراحية السابقة", data.pastSurgeries || "لا يوجد مسجل"],
                    ["جهة اتصال الطوارئ", (data.emergencyContactName || "—") + (data.emergencyRelationship ? " (" + data.emergencyRelationship + ")" : "") + (data.emergencyContactPhone ? " - " + data.emergencyContactPhone : "")],
                    ["ملاحظات إضافية", data.notes || "—"]
                ];
                medBody.innerHTML = "";
                const grid = document.createElement("div");
                grid.style.cssText = "display:grid;grid-template-columns:repeat(auto-fit,minmax(220px,1fr));gap:10px;";
                items.forEach(function (pair) {
                    const card = document.createElement("div");
                    card.className = "info-box";
                    card.style.marginBottom = "0";
                    const label = document.createElement("strong");
                    label.style.display = "block";
                    label.style.marginBottom = "4px";
                    label.textContent = pair[0];
                    const val = document.createElement("span");
                    val.textContent = pair[1];
                    card.appendChild(label);
                    card.appendChild(val);
                    grid.appendChild(card);
                });
                medBody.appendChild(grid);
            }

            medModal.hidden = false;
            medModal.style.display = "flex";
        });
    });
});
