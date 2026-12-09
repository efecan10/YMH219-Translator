using System.Text;
using System.Text.Json;
using Translator.Models;
using Translator.Services;

namespace Translator;

public sealed class AnaForm : Form
{
    private readonly CeviriServisi servis;
    private readonly ComboBox kaynak = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly ComboBox hedef = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly TextBox giris = new() { Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, AccessibleName = "Kaynak metin" };
    private readonly TextBox sonuc = new() { Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, ReadOnly = true, BackColor = Color.White, AccessibleName = "Çeviri sonucu" };
    private readonly Button cevir = new() { Text = "Çevir", Width = 110, Height = 36 };
    private readonly Button degistir = new() { Text = "Dilleri değiştir", Width = 130, Height = 36 };
    private readonly Button temizle = new() { Text = "Temizle", Width = 100, Height = 36 };
    private readonly Button kopyala = new() { Text = "Sonucu kopyala", Width = 140, Height = 36 };
    private readonly Label sayac = new() { AutoSize = true, Text = "0 / 500 bayt", ForeColor = Color.DimGray };
    private readonly Label durum = new() { Dock = DockStyle.Fill, Text = "Hazır. Bir metin yazıp Çevir düğmesine basın.", AutoEllipsis = true };
    private readonly ListBox gecmis = new() { Dock = DockStyle.Fill, HorizontalScrollbar = true, AccessibleName = "Çeviri geçmişi" };
    private readonly CancellationTokenSource kapanis = new();

    public AnaForm() : this(new CeviriServisi()) { }

    public AnaForm(CeviriServisi servis)
    {
        this.servis = servis;
        Text = "Çok Dilli Sözlük ve Çeviri";
        Font = new Font("Segoe UI", 10);
        ClientSize = new Size(880, 620);
        MinimumSize = new Size(760, 600);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(246, 248, 251);
        kaynak.Items.AddRange(Dil.ListeOlustur());
        hedef.Items.AddRange(Dil.ListeOlustur());
        kaynak.SelectedIndex = 0;
        hedef.SelectedIndex = 1;
        kaynak.AccessibleName = "Kaynak dil";
        hedef.AccessibleName = "Hedef dil";

        var duzen = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(22), ColumnCount = 2, RowCount = 10 };
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        foreach (int yukseklik in new[] { 42, 30, 38, 28, 0, 28, 48, 52, 28, 100 })
            duzen.RowStyles.Add(yukseklik == 0 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.Absolute, yukseklik));

        var baslik = new Label { Text = "Çok Dilli Sözlük ve Çeviri", Font = new Font(Font.FontFamily, 18, FontStyle.Bold), Dock = DockStyle.Fill, ForeColor = Color.FromArgb(32, 68, 105) };
        duzen.Controls.Add(baslik, 0, 0); duzen.SetColumnSpan(baslik, 2);
        var aciklama = new Label { Text = "MyMemory API ile kelime ve kısa metin çevirisi", AutoSize = true, ForeColor = Color.DimGray };
        duzen.Controls.Add(aciklama, 0, 1); duzen.SetColumnSpan(aciklama, 2);
        duzen.Controls.Add(kaynak, 0, 2); duzen.Controls.Add(hedef, 1, 2);
        duzen.Controls.Add(new Label { Text = "Kaynak metin", AutoSize = true }, 0, 3);
        duzen.Controls.Add(new Label { Text = "Çeviri sonucu", AutoSize = true }, 1, 3);
        duzen.Controls.Add(giris, 0, 4); duzen.Controls.Add(sonuc, 1, 4);
        duzen.Controls.Add(sayac, 0, 5);
        var dugmeler = new FlowLayoutPanel { Dock = DockStyle.Fill };
        dugmeler.Controls.AddRange([cevir, degistir, temizle, kopyala]);
        duzen.Controls.Add(dugmeler, 0, 6); duzen.SetColumnSpan(dugmeler, 2);
        duzen.Controls.Add(durum, 0, 7); duzen.SetColumnSpan(durum, 2);
        var gecmisBaslik = new Label { Text = "Bu oturumdaki çeviriler (son 20 kayıt)", AutoSize = true };
        duzen.Controls.Add(gecmisBaslik, 0, 8); duzen.SetColumnSpan(gecmisBaslik, 2);
        duzen.Controls.Add(gecmis, 0, 9); duzen.SetColumnSpan(gecmis, 2);
        Controls.Add(duzen);

        giris.TextChanged += (_, _) =>
        {
            int bayt = Encoding.UTF8.GetByteCount(giris.Text);
            sayac.Text = $"{bayt} / 500 bayt";
            sayac.ForeColor = bayt > CeviriServisi.EnFazlaBayt ? Color.Firebrick : Color.DimGray;
            sonuc.Clear();
        };
        kaynak.SelectedIndexChanged += (_, _) => sonuc.Clear();
        hedef.SelectedIndexChanged += (_, _) => sonuc.Clear();
        cevir.Click += async (_, _) => await CevirAsync();
        degistir.Click += (_, _) =>
        {
            int onceki = kaynak.SelectedIndex;
            kaynak.SelectedIndex = hedef.SelectedIndex;
            hedef.SelectedIndex = onceki;
            Bilgi("Diller değiştirildi.");
        };
        temizle.Click += (_, _) => { giris.Clear(); sonuc.Clear(); Bilgi("Metinler temizlendi."); giris.Focus(); };
        kopyala.Click += (_, _) =>
        {
            if (string.IsNullOrEmpty(sonuc.Text)) { Bilgi("Önce bir çeviri yapın.", true); return; }
            try { Clipboard.SetText(sonuc.Text); Bilgi("Çeviri panoya kopyalandı."); }
            catch (System.Runtime.InteropServices.ExternalException) { Bilgi("Panoya erişilemedi. Tekrar deneyin.", true); }
        };
        FormClosing += (_, _) => kapanis.Cancel();
        FormClosed += (_, _) => kapanis.Dispose();
    }

    private async Task CevirAsync()
    {
        if (kaynak.SelectedItem is not Dil kaynakDil || hedef.SelectedItem is not Dil hedefDil) return;
        Mesgul(true);
        sonuc.Clear();
        Bilgi("Çevriliyor, lütfen bekleyin...");
        try
        {
            string ceviri = await servis.CevirAsync(giris.Text, kaynakDil.Kod, hedefDil.Kod, kapanis.Token);
            if (IsDisposed || Disposing) return;
            sonuc.Text = ceviri;
            gecmis.Items.Insert(0, $"{DateTime.Now:HH:mm} | {kaynakDil.Ad} > {hedefDil.Ad} | {giris.Text.ReplaceLineEndings(" ")} → {ceviri.ReplaceLineEndings(" ")}");
            if (gecmis.Items.Count > 20) gecmis.Items.RemoveAt(20);
            Bilgi("Çeviri tamamlandı.");
        }
        catch (ArgumentException hata) { Bilgi(hata.Message, true); }
        catch (HttpRequestException) { Bilgi("Bağlantı kurulamadı. İnternet bağlantınızı kontrol edip tekrar deneyin.", true); }
        catch (OperationCanceledException)
        {
            if (!kapanis.IsCancellationRequested) Bilgi("Servis zamanında yanıt vermedi. Lütfen tekrar deneyin.", true);
        }
        catch (JsonException) { Bilgi("Servisten beklenmeyen bir yanıt geldi. Daha sonra tekrar deneyin.", true); }
        catch (InvalidOperationException hata) { Bilgi(hata.Message, true); }
        finally { if (!IsDisposed && !Disposing) Mesgul(false); }
    }

    private void Mesgul(bool mesgul)
    {
        cevir.Enabled = degistir.Enabled = temizle.Enabled = kaynak.Enabled = hedef.Enabled = !mesgul;
        giris.ReadOnly = mesgul;
        kopyala.Enabled = !mesgul;
        cevir.Text = mesgul ? "Çevriliyor..." : "Çevir";
    }

    private void Bilgi(string metin, bool hata = false)
    {
        if (IsDisposed || Disposing) return;
        durum.Text = metin;
        durum.ForeColor = hata ? Color.Firebrick : Color.FromArgb(32, 68, 105);
    }
}
