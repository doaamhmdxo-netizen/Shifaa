// Admin overview: real database analytics chart + user moderation modal.
document.addEventListener("DOMContentLoaded", function () {
    const styles = getComputedStyle(document.documentElement);
    const primaryColor = styles.getPropertyValue("--color-primary").trim() || "#087780";
    const mutedColor = styles.getPropertyValue("--color-text-muted").trim() || "#718482";
    const borderColor = styles.getPropertyValue("--color-border").trim() || "#e3ece9";
    const canvas = document.getElementById("appointments-chart");
    const isEnglish = () => document.documentElement.lang === "en";

    if (canvas && window.Chart) {
        let labelsAr = [];
        let labelsEn = [];
        let counts = [];
        try {
            labelsAr = JSON.parse(canvas.dataset.labelsAr || "[]");
            labelsEn = JSON.parse(canvas.dataset.labelsEn || "[]");
            counts = JSON.parse(canvas.dataset.counts || "[]");
        } catch (_) {
            labelsAr = ["يونيو", "يوليو", "أغسطس", "سبتمبر", "أكتوبر", "نوفمبر"];
            labelsEn = ["Jun", "Jul", "Aug", "Sep", "Oct", "Nov"];
            counts = [0, 0, 0, 0, 0, 0];
        }

        const getLabels = three => {
            const src = isEnglish() ? labelsEn : labelsAr;
            return three ? src.slice(-3) : src;
        };
        const getCounts = three => (three ? counts.slice(-3) : counts);

        Chart.defaults.font.family = styles.getPropertyValue("--font-family") || "Tajawal, sans-serif";
        Chart.defaults.color = mutedColor;

        const chart = new Chart(canvas, {
            type: "bar",
            data: {
                labels: getLabels(false),
                datasets: [
                    {
                        label: isEnglish() ? "Appointments" : "المواعيد المسجلة",
                        data: getCounts(false),
                        backgroundColor: primaryColor,
                        borderRadius: 5
                    }
                ]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: { legend: { display: false } },
                scales: {
                    x: { grid: { display: false } },
                    y: { beginAtZero: true, ticks: { precision: 0 }, grid: { color: borderColor } }
                }
            }
        });

        window.__shifaaAppointmentsChart = chart;
        const period = document.getElementById("ChartPeriod");
        if (period) {
            period.addEventListener("change", function () {
                const three = period.value === "3";
                chart.data.labels = getLabels(three);
                chart.data.datasets[0].data = getCounts(three);
                chart.update();
            });
        }

        window.addEventListener("shifaa:languagechange", () => {
            const three = document.getElementById("ChartPeriod")?.value === "3";
            chart.data.labels = getLabels(three);
            chart.data.datasets[0].label = isEnglish() ? "Appointments" : "المواعيد المسجلة";
            chart.update();
        });
    }

    // نافذة الإجراءات الرقابية للأدمن (إنذار / إيقاف مؤقت / حظر / تفعيل)
    function esc(v) {
        return String(v ?? "").replace(/[&<>"']/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", "\"": "&quot;", "'": "&#39;" }[c]));
    }

    function openModerationModal(opts) {
        const tokenInput = document.querySelector('#admin-antiforgery-holder input[name="__RequestVerificationToken"]');
        const tokenValue = tokenInput ? tokenInput.value : "";

        const backdrop = document.createElement("div");
        backdrop.className = "wf-dialog-backdrop";
        backdrop.innerHTML = `
            <section class="wf-dialog" role="dialog" aria-modal="true" aria-label="إجراء رقابي على الحساب">
                <header class="wf-dialog-head">
                    <h2>إجراء رقابي: ${esc(opts.targetName)} (${esc(opts.targetRole)})</h2>
                    <button class="wf-dialog-close" type="button" aria-label="إغلاق">×</button>
                </header>
                <form action="/Admin/ModerateUser" method="post" id="admin-moderate-form">
                    <input type="hidden" name="__RequestVerificationToken" value="${esc(tokenValue)}" />
                    <input type="hidden" name="targetUserId" value="${esc(opts.targetId)}" />
                    <input type="hidden" name="returnTab" value="${esc(opts.returnTab)}" />
                    <div class="wf-field">
                        <label for="mod-action-type">نوع الإجراء</label>
                        <select class="form-input" id="mod-action-type" name="actionType" required>
                            <option value="تحذير" ${opts.actionType === "تحذير" ? "selected" : ""}>إرسال إنذار رسمي</option>
                            <option value="إيقاف مؤقت" ${opts.actionType === "إيقاف مؤقت" ? "selected" : ""}>إيقاف مؤقت</option>
                            <option value="حظر" ${opts.actionType === "حظر" ? "selected" : ""}>حظر دائم</option>
                            <option value="تفعيل الحساب" ${opts.actionType === "تفعيل الحساب" ? "selected" : ""}>فك الحظر / تفعيل الحساب</option>
                        </select>
                    </div>
                    <div class="wf-field" id="mod-duration-wrap" ${opts.actionType === "إيقاف مؤقت" ? "" : "hidden"}>
                        <label for="mod-duration-days">مدة الإيقاف (بالأيام)</label>
                        <input class="form-input" id="mod-duration-days" name="durationDays" type="number" min="1" max="365" value="7" />
                    </div>
                    <div class="wf-field">
                        <label for="mod-reason">السبب / نص الإنذار (مطلوب)</label>
                        <textarea class="form-input" id="mod-reason" name="reason" rows="3" maxlength="500" required placeholder="اكتبي سبب القرار أو نص الإنذار الذي سيظهر للمستخدم..."></textarea>
                    </div>
                    <div class="wf-dialog-foot">
                        <button class="wf-btn" type="submit">تأكيد وتنفيذ القرار</button>
                        <button class="wf-btn soft" type="button" data-close>إلغاء</button>
                    </div>
                </form>
            </section>
        `;

        document.body.appendChild(backdrop);

        const close = () => backdrop.remove();
        backdrop.querySelector(".wf-dialog-close").addEventListener("click", close);
        backdrop.querySelector("[data-close]").addEventListener("click", close);
        backdrop.addEventListener("click", e => { if (e.target === backdrop) close(); });

        const actionSelect = backdrop.querySelector("#mod-action-type");
        const durationWrap = backdrop.querySelector("#mod-duration-wrap");
        actionSelect.addEventListener("change", () => {
            durationWrap.hidden = actionSelect.value !== "إيقاف مؤقت";
        });

        backdrop.querySelector("#mod-reason").focus();
    }

    document.addEventListener("click", function (event) {
        const btn = event.target.closest(".js-moderate-btn");
        if (!btn) return;
        event.preventDefault();
        openModerationModal({
            targetId: btn.dataset.targetId || "",
            targetName: btn.dataset.targetName || "",
            targetRole: btn.dataset.targetRole || "",
            actionType: btn.dataset.actionType || "تحذير",
            returnTab: btn.dataset.returnTab || "doctors"
        });
    });
});
