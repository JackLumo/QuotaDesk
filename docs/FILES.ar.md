<p align="center" dir="ltr"><a href="./FILES.md">简体中文</a> · <a href="./FILES.en.md">English</a> · <strong>العربية</strong> · <a href="./FILES.ja.md">日本語</a> · <a href="./FILES.es.md">Español</a> · <a href="./FILES.pt-BR.md">Português (Brasil)</a></p>

<div dir="rtl" lang="ar">

# دليل الملفات · QuotaDesk

[صفحة المشروع](../README.ar.md) · [دليل الاستخدام](../User-Guide-1.9.1.ar.md) · [الأمان والخصوصية](../SECURITY.ar.md)

## الجذر

| الملف | الوظيفة |
| --- | --- |
| [README.md](../README.md) | صفحة المشروع · 简体中文 |
| [README.en.md](../README.en.md) | صفحة المشروع · English |
| [README.ar.md](../README.ar.md) | صفحة المشروع · العربية |
| [README.ja.md](../README.ja.md) | صفحة المشروع · 日本語 |
| [README.es.md](../README.es.md) | صفحة المشروع · Español |
| [README.pt-BR.md](../README.pt-BR.md) | صفحة المشروع · Português (Brasil) |
| [使用说明-1.9.1.md](../使用说明-1.9.1.md) | دليل الاستخدام · 简体中文 |
| [User-Guide-1.9.1.en.md](../User-Guide-1.9.1.en.md) | دليل الاستخدام · English |
| [User-Guide-1.9.1.ar.md](../User-Guide-1.9.1.ar.md) | دليل الاستخدام · العربية |
| [User-Guide-1.9.1.ja.md](../User-Guide-1.9.1.ja.md) | دليل الاستخدام · 日本語 |
| [User-Guide-1.9.1.es.md](../User-Guide-1.9.1.es.md) | دليل الاستخدام · Español |
| [User-Guide-1.9.1.pt-BR.md](../User-Guide-1.9.1.pt-BR.md) | دليل الاستخدام · Português (Brasil) |
| [SECURITY.md](../SECURITY.md) | الأمان والخصوصية · 简体中文 |
| [SECURITY.en.md](../SECURITY.en.md) | الأمان والخصوصية · English |
| [SECURITY.ar.md](../SECURITY.ar.md) | الأمان والخصوصية · العربية |
| [SECURITY.ja.md](../SECURITY.ja.md) | الأمان والخصوصية · 日本語 |
| [SECURITY.es.md](../SECURITY.es.md) | الأمان والخصوصية · Español |
| [SECURITY.pt-BR.md](../SECURITY.pt-BR.md) | الأمان والخصوصية · Português (Brasil) |
| [LICENSE](../LICENSE) | نص رخصة MIT وإشعار حقوق النشر |
| [.gitignore](../.gitignore) | استبعاد بيانات الحساب ومخرجات البناء |

## النافذة وعناصر التحكم

| الملف | الوظيفة |
| --- | --- |
| [app/Desk.xaml](../app/Desk.xaml) | تخطيط نافذة التطبيق وأنماطها |
| [app/Desk.cs](../app/Desk.cs) | تشغيل البرنامج وإدارة الحسابات والفحوص |
| [app/Views.cs](../app/Views.cs) | القائمة والبطاقات والتصفية ونافذة التفاصيل |
| [app/Sky.cs](../app/Sky.cs) | الصور والسمات ومطابقة النافذة |

## الحصص والاشتراك

| الملف | الوظيفة |
| --- | --- |
| [app/Bridge.cs](../app/Bridge.cs) | التحقق من أداة سطر الأوامر والاتصال بها |
| [app/Quota.cs](../app/Quota.cs) | قراءة الحصص وحفظ النتائج محليًا |
| [app/Diagnosis.cs](../app/Diagnosis.cs) | تفسير الأخطاء وحالة الحساب |
| [app/Subscription.cs](../app/Subscription.cs) | جلب تواريخ Plus وتصنيفها |
| [app/Resets.cs](../app/Resets.cs) | قراءة عدد البطاقات وتواريخ الصلاحية |
| [app/LiveUsage.cs](../app/LiveUsage.cs) | مراقبة أحداث الاستخدام ومطابقتها |
| [app/LivePanel.cs](../app/LivePanel.cs) | عرض تحديثات المزامنة المحلية |
| [app/RefreshSettings.cs](../app/RefreshSettings.cs) | الفواصل الزمنية والتحديث بعد التبديل |

## الحسابات والسجل

| الملف | الوظيفة |
| --- | --- |
| [app/Desktop.cs](../app/Desktop.cs) | التحقق من هوية العملية وتوقيتها |
| [app/Switch.cs](../app/Switch.cs) | تنسيق التبديل والاستعادة عند الفشل |
| [app/WindowsHost.cs](../app/WindowsHost.cs) | تشغيل عميل ويندوز وتحديد نوافذه |
| [app/AutoClose.cs](../app/AutoClose.cs) | التحقق قبل الإنهاء القسري |
| [app/SharedHistory.cs](../app/SharedHistory.cs) | وصل مجلدات السجل وفصلها |

## البناء والرسومات

| الملف | الوظيفة |
| --- | --- |
| [app/build.ps1](../app/build.ps1) | تجميع البرنامج وتضمين الموارد |
| [app/MakeIcon.cs](../app/MakeIcon.cs) | إنشاء أيقونات ويندوز بأحجام متعددة |
| [app/QuotaDesk.png](../app/QuotaDesk.png) | الصورة الأصلية للأيقونة |
| [app/Icons.svg](../app/Icons.svg) | رموز الأزرار والحالات |
| [app/Lake.png](../app/Lake.png) | خلفية البحيرة |
| [app/Balloon.png](../app/Balloon.png) | رسم المنطاد |

## الاختبارات

| الملف | الوظيفة |
| --- | --- |
| [qa/check.ps1](../qa/check.ps1) | تجميع الاختبارات وتشغيلها |
| [qa/test.cs](../qa/test.cs) | الحصص والتخزين المؤقت والأخطاء |
| [qa/uitests.cs](../qa/uitests.cs) | النوافذ والمزامنة والتحديث |
| [qa/switchtests.cs](../qa/switchtests.cs) | محاكاة التبديل والاستعادة |
| [qa/closetests.cs](../qa/closetests.cs) | التحقق من إغلاق العمليات |
| [qa/historytests.cs](../qa/historytests.cs) | اختبار وصلات المجلدات |

## الأدلة والصور

| الملف | الوظيفة |
| --- | --- |
| [docs/FILES.md](../docs/FILES.md) | دليل الملفات · 简体中文 |
| [docs/FILES.en.md](../docs/FILES.en.md) | دليل الملفات · English |
| [docs/FILES.ar.md](../docs/FILES.ar.md) | دليل الملفات · العربية |
| [docs/FILES.ja.md](../docs/FILES.ja.md) | دليل الملفات · 日本語 |
| [docs/FILES.es.md](../docs/FILES.es.md) | دليل الملفات · Español |
| [docs/FILES.pt-BR.md](../docs/FILES.pt-BR.md) | دليل الملفات · Português (Brasil) |
| [docs/overview.png](../docs/overview.png) | مثال لقائمة الحسابات |
| [docs/cards.png](../docs/cards.png) | مثال للبطاقات |
| [docs/detail.png](../docs/detail.png) | مثال لتفاصيل الحساب |

</div>
