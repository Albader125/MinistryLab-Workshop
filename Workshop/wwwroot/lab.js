window.showReview = (dialog) => dialog.showModal();
window.setArabic = (arabic, reload = false) => {
  const lang = arabic ? "ar" : "en";
  document.cookie =
    "WorkshopLanguage=" +
    lang +
    "; Max-Age=31536000; Path=/; SameSite=Strict";
  document.documentElement.lang = lang;
  document.documentElement.dir = arabic ? "rtl" : "ltr";
  if (reload) location.reload();
};
window.isArabic = () => document.documentElement.lang === "ar";

