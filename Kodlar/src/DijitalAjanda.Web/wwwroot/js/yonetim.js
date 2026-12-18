// Yönetici paneli: geri alınması zor işlemlerden (pasifleştirme, rol değişikliği, silme) önce onay sorulur.
// Onay metni düğmenin data-onay özelliğindedir; JavaScript kapalıysa işlem onaysız yapılır.
document.addEventListener("click", function (e) {
    const dugme = e.target.closest("[data-onay]");
    if (dugme && !window.confirm(dugme.dataset.onay)) {
        e.preventDefault();
    }
});
