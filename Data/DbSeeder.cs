using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace SHIFAA.Data
{
    public static class DbSeeder
    {
        private const string DemoPassword = "Shifaa@123456";

        public static async Task SeedAsync(ShifaaDbContext db)
        {
            // نتأكد إن البيانات التجريبية مش متضافة قبل كده عشان منكررهاش عند كل تشغيل
            var alreadySeeded = await db.UserAccounts.AsNoTracking()
                .AnyAsync(u => u.Email == "doctor01@shifaa.eg" && u.PhoneNumber == "01090000001");

            if (alreadySeeded)
            {
                return;
            }

            var hasher = new PasswordHasher<UserAccount>();
            var sharedHash = hasher.HashPassword(new UserAccount(), DemoPassword);

            var existingEmails = new HashSet<string>(
                await db.UserAccounts.AsNoTracking().Select(u => u.Email.ToLower()).ToListAsync(),
                StringComparer.OrdinalIgnoreCase);

            var existingPhones = new HashSet<string>(
                await db.UserAccounts.AsNoTracking().Select(u => u.PhoneNumber).ToListAsync());

            var nowUtc = DateTime.UtcNow;

            var doctorSeeds = new (string Name, string Specialty, string Clinic, string Address, string Hospital, int Exp, decimal Fee, string Bio)[]
            {
                ("د. أحمد المنشاوي", "قلب وأوعية دموية", "عيادة النبض", "الدقي، الجيزة", "مستشفى مصر الدولي", 16, 500, "استشاري أمراض القلب والقسطرة التشخيصية ومتابعة ضغط الدم."),
                ("د. سلمى عبد الرحمن", "قلب وأوعية دموية", "مركز الشفاء للقلب", "مدينة نصر، القاهرة", "مستشفى دار الفؤاد", 12, 450, "أخصائية أمراض القلب والأوعية الدموية وفحص الإيكو."),
                ("د. طارق الشناوي", "قلب وأوعية دموية", "عيادة المعادي التخصصية", "المعادي، القاهرة", "مستشفى السلام الدولي", 20, 650, "استشاري أول جراحة وأمراض القلب والشرايين التاجية."),
                ("د. هبة مصطفى", "قلب وأوعية دموية", "عيادة الزمالك الطبية", "الزمالك، القاهرة", "مستشفى القصر العيني", 10, 400, "متخصصة في متابعة اضطرابات نبض القلب وارتفاع الكوليسترول."),

                ("د. كريم السعيد", "باطنة عامة", "عيادة الصفوة", "المهندسين، الجيزة", "مستشفى الصفا", 14, 350, "استشاري الباطنة العامة وأمراض الجهاز الهضمي والكبد."),
                ("د. نادية زكريا", "باطنة عامة", "عيادة النيل", "مصر الجديدة، القاهرة", "مستشفى كليوباترا", 18, 450, "استشارية الباطنة والسكري والغدد الصماء."),
                ("د. حسام الدين فؤاد", "باطنة عامة", "عيادة الهرم الطبي", "الهرم، الجيزة", "مستشفى الهرم", 9, 250, "أخصائي الباطنة العامة ومتابعة الأمراض المزمنة."),
                ("د. إيمان شوقي", "باطنة عامة", "عيادة التجمع كلينيك", "التجمع الخامس، القاهرة", "المستشفى الجوي التخصصي", 11, 400, "أخصائية الأمراض الباطنية والتغذية العلاجية."),

                ("د. يوسف التهامي", "طب الأطفال", "عيادة بسمة طفل", "الدقي، الجيزة", "مستشفى أبو الريش", 15, 350, "استشاري طب الأطفال وحديثي الولادة وحساسية الصدر."),
                ("د. ريم الجندي", "طب الأطفال", "عيادة الملاك الصغير", "مدينة نصر، القاهرة", "مستشفى الجلاء", 8, 300, "أخصائية طب الأطفال والتغذية والتطعيمات."),
                ("د. محمد عبد الغني", "طب الأطفال", "عيادة زايد كيدز", "الشيخ زايد، الجيزة", "مستشفى زايد التخصصي", 13, 450, "استشاري حديثي الولادة ومتابعة النمو عند الأطفال."),
                ("د. ياسمين فتحي", "طب الأطفال", "عيادة شبرا للأطفال", "شبرا، القاهرة", "مستشفى الدمرداش", 7, 200, "أخصائية طب الأطفال وأمراض الجهاز التنفسي."),

                ("د. شريف علام", "أسنان", "مركز برايت سمايل", "المهندسين، الجيزة", "", 12, 350, "أخصائي تجميل وزراعة الأسنان والتركيبات الثابتة."),
                ("د. مريم نبيل", "أسنان", "عيادة اللؤلؤة لطب الأسنان", "المعادي، القاهرة", "", 9, 300, "أخصائية تقويم الأسنان وعلاج الجذور بدون ألم."),
                ("د. عمر البنا", "أسنان", "عيادة التجمع دنتال", "التجمع الخامس، القاهرة", "", 15, 500, "استشاري جراحة الفم والأسنان والتركيبات التجميلية."),
                ("د. نوران سامي", "أسنان", "عيادة فيصل للأسنان", "فيصل، الجيزة", "", 6, 200, "طبيبة أسنان متخصصة في حشو العصب وأسنان الأطفال."),

                ("د. داليا حسني", "جلدية وتجميل", "عيادة بيور سكين", "الزمالك، القاهرة", "مستشفى الحوض المرصود", 14, 450, "استشارية الأمراض الجلدية والعلاج بالليزر."),
                ("د. مصطفى قاسم", "جلدية وتجميل", "مركز ديرما كير", "مصر الجديدة، القاهرة", "", 10, 350, "أخصائي الأمراض الجلدية وعلاج تساقط الشعر."),
                ("د. أميرة عادل", "جلدية وتجميل", "عيادة الدقي الجلدية", "الدقي، الجيزة", "", 8, 300, "أخصائية الجلدية والتناسلية والعناية بالبشرة."),

                ("د. خالد الرفاعي", "عظام ومفاصل", "مركز الحركة للعظام", "مدينة نصر، القاهرة", "معهد ناصر", 19, 550, "استشاري جراحة العظام والمفاصل وإصابات الملاعب."),
                ("د. تامر مجدي", "عظام ومفاصل", "عيادة العمود الفقري", "المهندسين، الجيزة", "مستشفى الهلال", 13, 450, "استشاري آلام العمود الفقري والغضروف ومفاصل الركبة."),
                ("د. وائل شكري", "عظام ومفاصل", "عيادة الجيزة للعظام", "الجيزة، الجيزة", "مستشفى أم المصريين", 11, 300, "أخصائي العظام والكسور وتأهيل ما بعد الجراحة."),

                ("د. غادة المهدي", "نساء وتوليد", "عيادة الأمومة الآمنة", "مصر الجديدة، القاهرة", "مستشفى الجلاء", 17, 500, "استشارية النساء والتوليد ومتابعة الحمل عالي الخطورة."),
                ("د. سماح رجب", "نساء وتوليد", "عيادة حياة", "فيصل، الجيزة", "مستشفى بولاق الدكرور", 10, 250, "أخصائية النساء والتوليد وتأخر الإنجاب."),
                ("د. نجلاء صبحي", "نساء وتوليد", "عيادة الشيخ زايد للمرأة", "الشيخ زايد، الجيزة", "مستشفى دار الفؤاد", 14, 600, "استشارية أمراض النساء والمناظير النسائية."),

                ("د. هاني عزمي", "طب وجراحة العيون", "مركز نور للعيون", "الدقي، الجيزة", "مستشفى المغربي", 21, 500, "استشاري جراحات الليزك والمياه البيضاء والشبكية."),
                ("د. لمياء توفيق", "طب وجراحة العيون", "عيادة المعادي للعيون", "المعادي، القاهرة", "مستشفى روض الفرج", 9, 350, "أخصائية فحص قاع العين وضغط العين للأطفال والكبار."),

                ("د. باسم رشوان", "أنف وأذن وحنجرة", "عيادة الصوت والسمع", "مدينة نصر، القاهرة", "مستشفى عين شمس التخصصي", 15, 400, "استشاري مناظير الجيوب الأنفية وجراحات الأذن."),
                ("د. علاء الدسوقي", "أنف وأذن وحنجرة", "عيادة المهندسين التخصصية", "المهندسين، الجيزة", "مستشفى القصر العيني", 12, 350, "أخصائي أمراض الأنف والأذن وحساسية الجيوب الأنفية."),

                ("د. أشرف سليمان", "مخ وأعصاب", "مركز الأعصاب التخصصي", "وسط البلد، القاهرة", "مستشفى الدمرداش", 22, 700, "استشاري المخ والأعصاب والصداع المزمن واضطرابات الأعصاب.")
            };

            var patientNames = new[]
            {
                "أحمد محمود علي", "سارة حسن إبراهيم", "يوسف عادل محمد", "نورهان طارق مصطفى", "كريم سامح عبد الله",
                "مريم خالد فؤاد", "عمر هشام صبري", "فاطمة الزهراء أحمد", "محمد شريف السيد", "آية مجدي كامل",
                "حسام أشرف نجيب", "دنيا ياسر عبد المنعم", "مصطفى جمال الدين", "هدى نبيل عبد الفتاح", "رامي وليد عزمي",
                "ياسمين علاء حسين", "زياد محمود رجب", "منة الله عمرو سعيد", "خالد وليد الشافعي", "رانيا تامر علام",
                "مازن إيهاب فاروق", "ندى مصطفى الجمل", "بلال أحمد قاسم", "سلمى حسام توفيق", "إبراهيم عادل رشوان",
                "هاجر صلاح الدين", "طارق محمد الدسوقي", "إسراء عماد شوقي", "علي هاني البنا", "ملك أشرف سليمان",
                "مروان تامر مجدي", "روان خالد الرفاعي", "سيف الدين وائل", "تسنيم سامي عفيفي", "عادل نادر صبحي",
                "يارا أيمن عبد الغني", "شادي باسم التهامي", "حبيبة علاء زكريا", "فارس أحمد المنشاوي", "بسنت شريف فوزي",
                "أنس محمد عبد الرحمن", "جنى كريم السعيد", "حمزة مصطفى قاسم", "ليلى حسام فؤاد", "زياد طارق الشناوي",
                "شيماء محسن عبد العزيز", "معاذ عمرو البنا", "دينا يحيى نصار", "يحيى حسن المتولي", "شهد رجب الشرقاوي"
            };

            var doctorUsers = new List<UserAccount>();
            var doctorProfiles = new List<DoctorProfile>();

            for (int i = 0; i < doctorSeeds.Length; i++)
            {
                var email = $"doctor{(i + 1):00}@shifaa.eg";
                var phone = $"0109000{(i + 1):0000}";
                if (existingEmails.Contains(email) || existingPhones.Contains(phone)) continue;

                var d = doctorSeeds[i];
                var user = new UserAccount
                {
                    FullName = d.Name,
                    Email = email,
                    PhoneNumber = phone,
                    PasswordHash = sharedHash,
                    Role = "doctor",
                    AccountStatus = "نشط",
                    CreatedAt = nowUtc.AddDays(-(90 - i))
                };
                db.UserAccounts.Add(user);
                doctorUsers.Add(user);
            }

            var patientUsers = new List<UserAccount>();
            for (int i = 0; i < patientNames.Length; i++)
            {
                var email = $"patient{(i + 1):00}@shifaa.eg";
                var phone = $"0119000{(i + 1):0000}";
                if (existingEmails.Contains(email) || existingPhones.Contains(phone)) continue;

                var user = new UserAccount
                {
                    FullName = patientNames[i],
                    Email = email,
                    PhoneNumber = phone,
                    PasswordHash = sharedHash,
                    Role = "patient",
                    AccountStatus = "نشط",
                    CreatedAt = nowUtc.AddDays(-(60 - (i % 50)))
                };
                db.UserAccounts.Add(user);
                patientUsers.Add(user);
            }

            await db.SaveChangesAsync();

            for (int i = 0; i < doctorUsers.Count; i++)
            {
                var d = doctorSeeds[i];
                var profile = new DoctorProfile
                {
                    UserAccountId = doctorUsers[i].Id,
                    Specialty = d.Specialty,
                    LicenseNumber = $"EG-MED-{10450 + i}",
                    ExperienceYears = d.Exp,
                    ConsultationFee = d.Fee,
                    HospitalName = string.IsNullOrWhiteSpace(d.Hospital) ? null : d.Hospital,
                    ClinicName = d.Clinic,
                    ClinicAddress = d.Address,
                    Bio = d.Bio
                };
                db.DoctorProfiles.Add(profile);
                doctorProfiles.Add(profile);
            }

            await db.SaveChangesAsync();

            if (doctorUsers.Count == 0 || patientUsers.Count == 0)
            {
                return;
            }

            // توليد مواعيد متنوعة لكل الأطباء والمرضى بدون تكرار نفس الموعد لنفس الطبيب
            var today = DateTime.UtcNow.AddHours(2).Date;
            var visitTypes = new[] { "استشارة أونلاين (فيديو)", "كشف جديد", "متابعة" };
            var timeSlots = new[] { "16:00", "16:30", "17:00", "17:30", "18:00" };
            var usedDoctorSlots = new HashSet<(int DoctorId, DateTime Slot)>();
            var createdAppointments = new List<AppointmentRecord>();

            // نضمن لكل طبيب من الـ 30 طبيب 3 مواعيد على الأقل (90 موعدًا إجمالًا) تغطي الـ 50 مريضًا
            for (int i = 0; i < 90; i++)
            {
                var docIndex = i % doctorUsers.Count;
                var patIndex = i % patientUsers.Count;
                var docUser = doctorUsers[docIndex];
                var patUser = patientUsers[patIndex];

                string status;
                DateTime slotLocal;

                if (i < 48)
                {
                    // مواعيد مكتملة في الشهور الستة الماضية (تظهر في الرسم البياني وتاريخ المواعيد)
                    status = "مكتمل";
                    var monthsAgo = i % 6;
                    var dayOffset = (i / 6) % 20 + 1;
                    var baseDate = new DateTime(today.Year, today.Month, 1).AddMonths(-monthsAgo).AddDays(dayOffset);
                    var slotStr = timeSlots[i % timeSlots.Length];
                    slotLocal = DateTime.ParseExact($"{baseDate:yyyy-MM-dd} {slotStr}", "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                }
                else if (i < 66)
                {
                    // مواعيد قادمة مؤكدة
                    status = "تم التأكيد";
                    var futureDate = today.AddDays((i % 5) + 1);
                    var slotStr = timeSlots[(i / 5) % timeSlots.Length];
                    slotLocal = DateTime.ParseExact($"{futureDate:yyyy-MM-dd} {slotStr}", "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                }
                else if (i < 81)
                {
                    // مواعيد قادمة بانتظار التأكيد
                    status = "بانتظار التأكيد";
                    var futureDate = today.AddDays(((i + 2) % 5) + 1);
                    var slotStr = timeSlots[((i + 1) / 3) % timeSlots.Length];
                    slotLocal = DateTime.ParseExact($"{futureDate:yyyy-MM-dd} {slotStr}", "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                }
                else
                {
                    // مواعيد ملغاة (AppointmentAt = null حتى لا تستهلك الموعد)
                    status = "ملغى";
                    slotLocal = today.AddDays((i % 4) + 1).AddHours(17);
                }

                // لو التوقيت اتاخد قبل كده لنفس الطبيب نحركه ليوم/ساعة تالية
                if (status != "ملغى")
                {
                    while (usedDoctorSlots.Contains((docUser.Id, slotLocal)))
                    {
                        slotLocal = slotLocal.AddDays(1);
                    }
                    usedDoctorSlots.Add((docUser.Id, slotLocal));
                }

                var appt = new AppointmentRecord
                {
                    PatientUserId = patUser.Id,
                    DoctorUserId = docUser.Id,
                    PatientName = patUser.FullName,
                    PatientPhone = patUser.PhoneNumber,
                    DoctorName = docUser.FullName,
                    AppointmentTime = slotLocal.ToString("yyyy-MM-dd HH:mm"),
                    AppointmentAt = status == "ملغى" ? null : slotLocal,
                    VisitType = visitTypes[i % visitTypes.Length],
                    Status = status,
                    Notes = i % 3 == 0 ? "متابعة دورية وقياس المؤشرات الحيوية." : null,
                    CreatedAt = slotLocal.AddDays(-2).ToUniversalTime()
                };

                db.AppointmentRecords.Add(appt);
                createdAppointments.Add(appt);
            }

            await db.SaveChangesAsync();

            // إضافة تقييمات لكل طبيب من الـ 30 طبيب من المرضى اللي حجزوا عنده
            var reviewComments = new[]
            {
                "دكتور ممتاز جدًا ومستمع جيد وبيشرح الحالة ببساطة ووضوح.",
                "الالتزام بالمواعيد رائع والكشف كان دقيق ومريح جدًا.",
                "خبرة واضحة وتعامل محترم جدًا، أنصح بالحجز معه.",
                "الاستشارة أونلاين كانت منظمة وسريعة والروشتة وصلت فورًا.",
                "متابعة ممتازة بعد الكشف ورد سريع على الاستفسارات.",
                "تجربة جيدة جدًا والعيادة منظمة ومواعيدها مضبوطة."
            };
            var ratingsPool = new[] { 5, 5, 4, 5, 4, 5, 4, 3, 5 };
            var reviewPairs = new HashSet<(int DoctorUserId, int PatientUserId)>();

            for (int d = 0; d < doctorUsers.Count; d++)
            {
                var docUser = doctorUsers[d];
                var docProfile = doctorProfiles[d];
                var eligibleAppointments = createdAppointments
                    .Where(a => a.DoctorUserId == docUser.Id && a.Status != "ملغى" && a.PatientUserId != null)
                    .ToList();

                int reviewIndex = 0;
                foreach (var appt in eligibleAppointments)
                {
                    var pid = appt.PatientUserId!.Value;
                    if (!reviewPairs.Add((docUser.Id, pid))) continue;

                    var rating = ratingsPool[(d + reviewIndex) % ratingsPool.Length];
                    var comment = reviewComments[(d + reviewIndex) % reviewComments.Length];
                    db.DoctorReviewRecords.Add(new DoctorReviewRecord
                    {
                        DoctorProfileId = docProfile.Id,
                        DoctorUserId = docUser.Id,
                        PatientUserId = pid,
                        PatientName = appt.PatientName,
                        DoctorName = docUser.FullName,
                        Rating = rating,
                        Comment = comment,
                        CreatedAt = nowUtc.AddDays(-(15 - (reviewIndex % 10))),
                        UpdatedAt = nowUtc.AddDays(-(15 - (reviewIndex % 10)))
                    });
                    reviewIndex++;
                }
            }

            // إضافة روشتات طبية للمواعيد المكتملة
            var rxDetails = new[]
            {
                "فيتامين د 1000 وحدة — كبسولة يوميًا بعد الغداء لمدة شهر.",
                "أوميجا 3 — قرص واحد يوميًا بعد الأكل مع قياس الضغط أسبوعيًا.",
                "باراسيتامول 500 مجم — عند اللزوم بحد أقصى 3 مرات يوميًا بعد الأكل.",
                "مضاد للالتهاب — قرص كل 12 ساعة لمدة 5 أيام مع راحة تامة.",
                "بخاخ للجيوب الأنفية — رشة صباحًا ومساءً لمدة أسبوعين.",
                "مقوي عام ومكمل حديد — كبسولة واحدة بعد الإفطار يوميًا."
            };

            var completedAppts = createdAppointments.Where(a => a.Status == "مكتمل").Take(30).ToList();
            for (int i = 0; i < completedAppts.Count; i++)
            {
                var appt = completedAppts[i];
                db.PrescriptionRecords.Add(new PrescriptionRecord
                {
                    PatientUserId = appt.PatientUserId,
                    DoctorUserId = appt.DoctorUserId,
                    PatientName = appt.PatientName,
                    DoctorName = appt.DoctorName ?? "طبيب شفاء",
                    Details = rxDetails[i % rxDetails.Length],
                    Status = "تم إصدارها",
                    CreatedAt = nowUtc.AddDays(-(i + 1))
                });
            }

            // رسائل دعم متنوعة تظهر في لوحة الأدمن
            var supportSeeds = new[]
            {
                new SupportMessageRecord { SenderName = patientUsers[0].FullName, Email = patientUsers[0].Email, Role = "patient", Source = "لوحة المريض", Kind = "استفسار", Subject = "تعديل ميعاد الاستشارة", Message = "هل يمكن تغيير ميعاد الاستشارة ليوم آخر قبل البدء؟", Status = "جديدة", CreatedAt = nowUtc.AddHours(-6) },
                new SupportMessageRecord { SenderName = doctorUsers[0].FullName, Email = doctorUsers[0].Email, Role = "doctor", Source = "لوحة الطبيب", Kind = "اقتراح", Subject = "إضافة مواعيد مسائية", Message = "أرغب في إتاحة مواعيد إضافية من 8 إلى 10 مساءً.", Status = "قيد المراجعة", CreatedAt = nowUtc.AddDays(-1) },
                new SupportMessageRecord { SenderName = patientUsers[2].FullName, Email = patientUsers[2].Email, Role = "patient", Source = "الرئيسية", Kind = "طلب مساعدة", Subject = "توصيل الدواء", Message = "كيف أتابع حالة طلب الروشتة مع الصيدلية؟", Status = "تم الرد", Reply = "يمكنك متابعة حالة الطلب من صفحة أقرب صيدلية وسنتواصل معك فور التأكيد.", CreatedAt = nowUtc.AddDays(-2) },
                new SupportMessageRecord { SenderName = doctorUsers[4].FullName, Email = doctorUsers[4].Email, Role = "doctor", Source = "لوحة الطبيب", Kind = "مشكلة تقنية", Subject = "تحديث عنوان العيادة", Message = "تم تعديل عنوان العيادة بنجاح، شكرًا لسرعة الاستجابة.", Status = "مغلقة", Reply = "يسعدنا خدمتك دائمًا في شفاء.", CreatedAt = nowUtc.AddDays(-4) }
            };
            db.SupportMessageRecords.AddRange(supportSeeds);

            // محادثات نموذجية بين أول 5 مرضى وأول 5 أطباء
            for (int i = 0; i < 5; i++)
            {
                var doc = doctorUsers[i];
                var pat = patientUsers[i];
                var key = $"{Math.Min(doc.Id, pat.Id)}_{Math.Max(doc.Id, pat.Id)}";
                db.ChatMessageRecords.Add(new ChatMessageRecord
                {
                    ConversationKey = key,
                    SenderId = pat.Id,
                    SenderName = pat.FullName,
                    SenderRole = "patient",
                    ReceiverId = doc.Id,
                    MessageType = "text",
                    TextContent = "السلام عليكم يا دكتور، كنت حابب أستفسر عن التحاليل المطلوبة قبل الميعاد.",
                    SentAt = nowUtc.AddHours(-(10 - i))
                });
                db.ChatMessageRecords.Add(new ChatMessageRecord
                {
                    ConversationKey = key,
                    SenderId = doc.Id,
                    SenderName = doc.FullName,
                    SenderRole = "doctor",
                    ReceiverId = pat.Id,
                    MessageType = "text",
                    TextContent = "وعليكم السلام، يفضّل إحضار آخر صورة دم كاملة وقياس الضغط الأخير.",
                    SentAt = nowUtc.AddHours(-(9 - i))
                });
            }

            await db.SaveChangesAsync();
        }
    }
}
