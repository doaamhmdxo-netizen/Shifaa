// صفحة الحجز: تحديث ملخص الموعد وتعطيل الأوقات المحجوزة مسبقًا لنفس الطبيب
document.addEventListener('DOMContentLoaded', () => {
    const form = document.querySelector('.booking-layout');
    if (!form) return;

    let bookedSlots = [];
    try {
        bookedSlots = JSON.parse(form.dataset.bookedSlots || '[]');
    } catch (_) {
        bookedSlots = [];
    }
    const bookedSet = new Set(bookedSlots);

    const summaryDate = document.getElementById('SummaryDate');
    const summaryTime = document.getElementById('SummaryTime');
    const dateInputs = Array.from(form.querySelectorAll('[name="AppointmentDate"]'));
    const timeInputs = Array.from(form.querySelectorAll('[name="AppointmentTime"]'));

    function refreshAvailability() {
        const selectedDate = dateInputs.find(d => d.checked)?.value || '';
        let firstAvailable = null;

        timeInputs.forEach(input => {
            const key = `${selectedDate} ${input.value}`;
            const taken = selectedDate !== '' && bookedSet.has(key);
            input.disabled = taken;
            const label = form.querySelector(`label[for="${input.id}"]`);
            if (label) {
                label.style.opacity = taken ? '0.45' : '';
                label.style.textDecoration = taken ? 'line-through' : '';
                label.style.pointerEvents = taken ? 'none' : '';
                label.title = taken ? 'هذا الموعد محجوز بالفعل' : '';
            }
            if (!taken && !firstAvailable) {
                firstAvailable = input;
            }
            if (taken && input.checked) {
                input.checked = false;
            }
        });

        const checkedTime = timeInputs.find(t => t.checked && !t.disabled);
        if (!checkedTime && firstAvailable) {
            firstAvailable.checked = true;
        }
        const activeTime = timeInputs.find(t => t.checked && !t.disabled);
        if (summaryTime) {
            summaryTime.textContent = activeTime ? (activeTime.dataset.summary || activeTime.value) : 'لا توجد مواعيد متاحة لهذا اليوم';
        }
    }

    dateInputs.forEach(input => {
        input.addEventListener('change', () => {
            if (summaryDate && input.checked) summaryDate.textContent = input.dataset.summary || input.value;
            refreshAvailability();
        });
    });

    timeInputs.forEach(input => {
        input.addEventListener('change', () => {
            if (summaryTime && input.checked) summaryTime.textContent = input.dataset.summary || input.value;
        });
    });

    refreshAvailability();

    // "الحجز لنفسي": بنرجّع الاسم اللي جاي من السيرفر، و"لشخص آخر": بنفضّي الحقول
    const nameInput = form.querySelector('[name="PatientName"]');
    const phoneInput = form.querySelector('[name="PhoneNumber"]');
    const ownName = nameInput ? nameInput.value : '';
    form.querySelectorAll('[name="BookingFor"]').forEach(choice => {
        choice.addEventListener('change', () => {
            if (!choice.checked || !nameInput) return;
            if (choice.value === 'Self') { nameInput.value = ownName; }
            else { nameInput.value = ''; if (phoneInput) phoneInput.value = ''; nameInput.focus(); }
        });
    });

    form.addEventListener('submit', event => {
        if (!form.reportValidity()) event.preventDefault();
    });
});
