// PazarYeri - ortak JavaScript / jQuery kodları
// Tüm AJAX istekleri burada tanımlı yardımcılarla yapılır.

// Her AJAX isteğine anti-forgery token header'ı eklenir (sunucuda [ValidateAntiForgeryToken])
$.ajaxSetup({
    headers: { "RequestVerificationToken": $('#ajaxToken input[name="__RequestVerificationToken"]').val() }
});

// Sağ altta bildirim (Bootstrap toast) gösterir — DOM'a dinamik eleman ekleme
function bildir(mesaj, tur = "success") {
    const ikon = { success: "check-circle-fill", danger: "x-circle-fill", info: "info-circle-fill", warning: "exclamation-triangle-fill" }[tur];
    const $toast = $(`
        <div class="toast align-items-center text-bg-${tur} border-0" role="alert">
            <div class="d-flex">
                <div class="toast-body"><i class="bi bi-${ikon} me-1"></i></div>
                <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button>
            </div>
        </div>`);
    $toast.find(".toast-body").append(document.createTextNode(mesaj));
    $("#bildirimler").append($toast);
    const t = new bootstrap.Toast($toast[0], { delay: 2500 });
    $toast.on("hidden.bs.toast", () => $toast.remove());
    t.show();
}

// Menüdeki sepet rozetini günceller
function sepetRozetiniAyarla(sayi) {
    const $r = $("#sepetRozet");
    $r.text(sayi).toggleClass("d-none", !sayi);
}

function sepetSayisiniYukle() {
    if (!$("#sepetRozet").length) return;
    $.get("/Sepet/Sayi", r => sepetRozetiniAyarla(r.sayi));
}

// Basit HTML kaçışı (arama önerilerinde kullanıcıdan gelen metin için)
function kacis(s) {
    return $("<div>").text(s ?? "").html();
}

$(function () {
    sepetSayisiniYukle();

    // ---------- Canlı arama (AJAX + JSON) ----------
    let aramaZamanlayici;
    const $kutu = $("#aramaKutusu"), $oneriler = $("#aramaOnerileri");

    $kutu.on("input", function () {
        clearTimeout(aramaZamanlayici);
        const q = $(this).val().trim();
        if (q.length < 2) { $oneriler.addClass("d-none").empty(); return; }

        aramaZamanlayici = setTimeout(() => {
            $.getJSON("/Home/Ara", { q }, sonuc => {
                $oneriler.empty();
                if (!sonuc.length) {
                    $oneriler.append(`<div class="list-group-item text-muted small">"${kacis(q)}" için sonuç bulunamadı</div>`);
                } else {
                    sonuc.forEach(u => {
                        const gorsel = u.gorsel ? `<img src="${kacis(u.gorsel)}" alt="">` : `<span class="tablo-gorsel d-inline-block"></span>`;
                        $oneriler.append(`
                            <a href="/Home/Detay/${u.id}" class="list-group-item list-group-item-action d-flex align-items-center gap-2">
                                ${gorsel}
                                <div class="flex-grow-1 small"><div class="fw-semibold">${kacis(u.ad)}</div><div class="text-muted">${kacis(u.marka)}</div></div>
                                <span class="text-turuncu fw-bold small">${kacis(u.fiyat)}</span>
                            </a>`);
                    });
                }
                $oneriler.removeClass("d-none");
            });
        }, 250);
    });

    // Dışarı tıklanınca öneriler kapanır
    $(document).on("click", e => {
        if (!$(e.target).closest(".arama-kutusu").length) $oneriler.addClass("d-none");
    });

    // ---------- Sepete ekle (AJAX) ----------
    $(document).on("click", ".js-sepete-ekle", function () {
        const $btn = $(this);
        const adetSecici = $btn.data("adet-input");
        const adet = adetSecici ? parseInt($(adetSecici).val()) || 1 : 1;

        $btn.prop("disabled", true);
        $.post("/Sepet/Ekle", { urunId: $btn.data("urun-id"), adet })
            .done(r => {
                bildir(r.mesaj, r.ok ? "success" : "warning");
                if (r.ok) sepetRozetiniAyarla(r.sayi);
            })
            .fail(() => bildir("Bir hata oluştu.", "danger"))
            .always(() => $btn.prop("disabled", false));
    });

    // ---------- Favori ekle / çıkar (AJAX) ----------
    $(document).on("click", ".js-favori", function (e) {
        e.preventDefault();
        const $btn = $(this);
        $.post("/Favori/Degistir", { urunId: $btn.data("urun-id") })
            .done(r => {
                if (!r.ok) return bildir(r.mesaj, "warning");
                $btn.find("i").toggleClass("bi-heart", !r.favorideMi).toggleClass("bi-heart-fill", r.favorideMi);
                bildir(r.mesaj, "success");
                // Favoriler sayfasındaysak kartı kaldır
                if (!r.favorideMi && $btn.closest(".js-favori-kart").length) {
                    $btn.closest(".js-favori-kart").fadeOut(200, function () { $(this).remove(); });
                }
            })
            .fail(() => bildir("Bir hata oluştu.", "danger"));
    });

    // ---------- Silme onayı ----------
    $(document).on("submit", "form.js-onayli", function () {
        return confirm($(this).data("mesaj") || "Emin misiniz?");
    });
});
