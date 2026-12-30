<p align="center" dir="ltr"><a href="../zh-CN/FILES.md">简体中文</a> · <a href="../en/FILES.md">English</a> · <strong>العربية</strong> · <a href="../ja/FILES.md">日本語</a> · <a href="../es/FILES.md">Español</a> · <a href="../pt-BR/FILES.md">Português (Brasil)</a></p>

<div dir="rtl" lang="ar">

# دليل الملفات · QuotaDesk

[صفحة المشروع](./README.md) · [دليل الاستخدام](./GUIDE.md) · [الأمان والخصوصية](./SECURITY.md)

## الجذر

| الملف | الوظيفة |
| --- | --- |
| [LICENSE](../../LICENSE) | نص رخصة MIT + Commons Clause 1.0 وإشعار حقوق النشر |
| [.gitignore](../../.gitignore) | استبعاد بيانات الحساب ومخرجات البناء |

## النافذة وعناصر التحكم

| الملف | الوظيفة |
| --- | --- |
| [app/Desk.xaml](../../app/Desk.xaml) | تخطيط نافذة التطبيق وأنماطها |
| [app/Desk.cs](../../app/Desk.cs) | تشغيل البرنامج وإدارة الحسابات والفحوص |
| [app/AppTray.cs](../../app/AppTray.cs) | إدارة أيقونة البرنامج والنافذة والقوائم والخروج |
| [app/Uninstall.cs](../../app/Uninstall.cs) | التحقق من الملف التنفيذي الحالي وتجهيز إزالته |
| [app/Uninstall.ps1](../../app/Uninstall.ps1) | أمر مضمّن يحذف الملف المحدد وحده بعد الخروج |
| [app/Views.cs](../../app/Views.cs) | القائمة والبطاقات والتصفية ونافذة التفاصيل |
| [app/Sky.cs](../../app/Sky.cs) | الصور والسمات ومطابقة النافذة |

## الحصص والاشتراك

| الملف | الوظيفة |
| --- | --- |
| [app/Bridge.cs](../../app/Bridge.cs) | التحقق من أداة سطر الأوامر والاتصال بها |
| [app/Quota.cs](../../app/Quota.cs) | قراءة الحصص وحفظ النتائج محليًا |
| [app/Diagnosis.cs](../../app/Diagnosis.cs) | تفسير الأخطاء وحالة الحساب |
| [app/Subscription.cs](../../app/Subscription.cs) | جلب تواريخ Plus وتصنيفها |
| [app/Resets.cs](../../app/Resets.cs) | قراءة عدد البطاقات وتواريخ الصلاحية |
| [app/LiveUsage.cs](../../app/LiveUsage.cs) | مراقبة أحداث الاستخدام ومطابقتها |
| [app/LivePanel.cs](../../app/LivePanel.cs) | عرض تحديثات المزامنة المحلية |
| [app/TokenReader.cs](../../app/TokenReader.cs) | قراءة أحداث الاستهلاك وإزالة التكرار |
| [app/TokenUsage.cs](../../app/TokenUsage.cs) | جمع الاستهلاك وتقدير تكلفة API |
| [app/TokenPanel.cs](../../app/TokenPanel.cs) | اختيار الحسابات والفترات والنماذج |
| [app/RefreshSettings.cs](../../app/RefreshSettings.cs) | ضبط مؤقت التحديث وإعادة بدء الفترة بعد التبديل |

## الحسابات والسجل

| الملف | الوظيفة |
| --- | --- |
| [app/Desktop.cs](../../app/Desktop.cs) | التحقق من هوية العملية وتوقيتها |
| [app/Switch.cs](../../app/Switch.cs) | تنسيق التبديل والاستعادة عند الفشل |
| [app/WindowsHost.cs](../../app/WindowsHost.cs) | تشغيل عميل ويندوز وتحديد نوافذه |
| [app/AutoClose.cs](../../app/AutoClose.cs) | طلب الخروج مع إمكان الإلغاء والتحقق من العملية قبل إنهائها بالقوة |
| [app/SharedHistory.cs](../../app/SharedHistory.cs) | التحقق من مسارات السجل وفصل الوصلات القديمة غير المستخدمة عند الطلب |
| [app/SessionIndex.cs](../../app/SessionIndex.cs) | يفتح الفهرس المشترك للقراءة فقط ويتحقق من المسارات وترويسات الملفات. |
| [app/TaskHistory.cs](../../app/TaskHistory.cs) | يعرض المهام الحديثة ويتحقق من ملفاتها ومعايناتها. |
| [app/TaskPanel.cs](../../app/TaskPanel.cs) | يعرض المهام المحلية عند الطلب وملخص التشخيص دون بيانات الحساب أو المهمة. |
| [app/LocalLibrary.cs](../../app/LocalLibrary.cs) | قراءة المشاريع المحلية والنص المحفوظ مؤقتًا |
| [app/LibraryPanel.cs](../../app/LibraryPanel.cs) | البحث في المهام وعرض النص المحلي |
| [app/CompressedHistory.cs](../../app/CompressedHistory.cs) | قراءة الجلسات المضغوطة في الذاكرة |
| [app/ProjectHistory.cs](../../app/ProjectHistory.cs) | قراءة معرّفات المشاريع والمسارات وارتباط المحادثات |
| [app/ProjectSettings.cs](../../app/ProjectSettings.cs) | قراءة إعدادات المشاريع من SQLite أو JSON |
| [app/Sidebar.cs](../../app/Sidebar.cs) | التحقق من السجل وحماية الوصلات المستخدمة |

## البناء والرسومات

| الملف | الوظيفة |
| --- | --- |
| [app/build.ps1](../../app/build.ps1) | تجميع البرنامج وتضمين الموارد |
| [app/dependencies.ps1](../../app/dependencies.ps1) | التحقق من الحزم ودمجها |
| [app/THIRD-PARTY-NOTICES.txt](../../app/THIRD-PARTY-NOTICES.txt) | تراخيص وإشعارات الجهات الأخرى |
| [app/MakeIcon.cs](../../app/MakeIcon.cs) | إنشاء أيقونات ويندوز بأحجام متعددة |
| [app/QuotaDesk.png](../../app/QuotaDesk.png) | الصورة الأصلية للأيقونة |
| [app/Icons.svg](../../app/Icons.svg) | رموز الأزرار والحالات |
| [app/Lake.png](../../app/Lake.png) | خلفية البحيرة |
| [app/Balloon.png](../../app/Balloon.png) | رسم المنطاد |

## الاختبارات

| الملف | الوظيفة |
| --- | --- |
| [qa/check.ps1](../../qa/check.ps1) | تجميع الاختبارات وتشغيلها |
| [qa/test.cs](../../qa/test.cs) | الحصص والتخزين المؤقت والأخطاء |
| [qa/tokentests.cs](../../qa/tokentests.cs) | اختبارات الإجماليات والإسناد والضغط والتسعير |
| [qa/uitests.cs](../../qa/uitests.cs) | النوافذ والمزامنة والتحديث |
| [qa/switchtests.cs](../../qa/switchtests.cs) | اختبار التبديل المحلي والإلغاء والاستعادة |
| [qa/offlinetests.cs](../../qa/offlinetests.cs) | اختبار انتهاء المهلة وإعادة المحاولة والتبديل أثناء توقف التحديث |
| [qa/removaltests.cs](../../qa/removaltests.cs) | اختبار الإزالة دون اتصال وحماية البيانات وهوية الحساب |
| [qa/traytests.cs](../../qa/traytests.cs) | اختبار الأيقونة والإزالة الذاتية لنسخة مؤقتة |
| [qa/closetests.cs](../../qa/closetests.cs) | التحقق من إغلاق العمليات |
| [qa/historytests.cs](../../qa/historytests.cs) | اختبار وصلات المجلدات |
| [qa/sidebartests.cs](../../qa/sidebartests.cs) | يقارن الفهرس المشترك وارتباطات المشاريع ومواضع التثبيت اليدوي. |
| [qa/projecttests.cs](../../qa/projecttests.cs) | يختبر المجلدات المشتركة والتبديل المتكرر وحماية الإعدادات وقائمة المشاريع الأصلية. |

## الأدلة والصور

| الملف | الوظيفة |
| --- | --- |
| [docs/overview.png](../overview.png) | مثال لقائمة الحسابات |
| [docs/cards.png](../cards.png) | مثال للبطاقات |
| [docs/detail.png](../detail.png) | مثال لتفاصيل الحساب |
| [docs/token-usage.png](../token-usage.png) | إجمالي الرموز لحسابات تجريبية |

## الأدلة حسب اللغة

| الملف | الوظيفة |
| --- | --- |
| [README.md](../../README.md) | صفحة المشروع · 简体中文 |
| [SECURITY.md](../../SECURITY.md) | الأمان والخصوصية · 简体中文 |
| [docs/ar/FILES.md](./FILES.md) | دليل الملفات · العربية |
| [docs/ar/GUIDE.md](./GUIDE.md) | دليل الاستخدام · العربية |
| [docs/ar/README.md](./README.md) | صفحة المشروع · العربية |
| [docs/ar/SECURITY.md](./SECURITY.md) | الأمان والخصوصية · العربية |
| [docs/en/FILES.md](../en/FILES.md) | دليل الملفات · English |
| [docs/en/GUIDE.md](../en/GUIDE.md) | دليل الاستخدام · English |
| [docs/en/README.md](../en/README.md) | صفحة المشروع · English |
| [docs/en/SECURITY.md](../en/SECURITY.md) | الأمان والخصوصية · English |
| [docs/es/FILES.md](../es/FILES.md) | دليل الملفات · Español |
| [docs/es/GUIDE.md](../es/GUIDE.md) | دليل الاستخدام · Español |
| [docs/es/README.md](../es/README.md) | صفحة المشروع · Español |
| [docs/es/SECURITY.md](../es/SECURITY.md) | الأمان والخصوصية · Español |
| [docs/ja/FILES.md](../ja/FILES.md) | دليل الملفات · 日本語 |
| [docs/ja/GUIDE.md](../ja/GUIDE.md) | دليل الاستخدام · 日本語 |
| [docs/ja/README.md](../ja/README.md) | صفحة المشروع · 日本語 |
| [docs/ja/SECURITY.md](../ja/SECURITY.md) | الأمان والخصوصية · 日本語 |
| [docs/pt-BR/FILES.md](../pt-BR/FILES.md) | دليل الملفات · Português (Brasil) |
| [docs/pt-BR/GUIDE.md](../pt-BR/GUIDE.md) | دليل الاستخدام · Português (Brasil) |
| [docs/pt-BR/README.md](../pt-BR/README.md) | صفحة المشروع · Português (Brasil) |
| [docs/pt-BR/SECURITY.md](../pt-BR/SECURITY.md) | الأمان والخصوصية · Português (Brasil) |
| [docs/zh-CN/FILES.md](../zh-CN/FILES.md) | دليل الملفات · 简体中文 |
| [docs/zh-CN/GUIDE.md](../zh-CN/GUIDE.md) | دليل الاستخدام · 简体中文 |

</div>
