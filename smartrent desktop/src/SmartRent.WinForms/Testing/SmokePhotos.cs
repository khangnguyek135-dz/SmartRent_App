using System.Drawing.Imaging;

namespace SmartRent.WinForms;

// Kiểm tra tải ảnh bằng tệp thật và cửa sổ ảnh phòng.
public partial class FrmChinh
{
    private async Task CheckPhotosAsync(Action<Form, string> capture, SqlSmoke? test, TextWriter log)
    {
        var folder = Directory.CreateTempSubdirectory("smartrent-anh-").FullName;
        try
        {
            string Make(string name, int width, int height, Color color, ImageFormat format, bool rotated = false)
            {
                using var image = new Bitmap(width, height);
                using (var g = Graphics.FromImage(image))
                {
                    g.Clear(color);
                    g.FillEllipse(Brushes.White, width / 4, height / 4, width / 2, height / 2);
                }
                if (rotated)
                {
                    var tag = (PropertyItem)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(PropertyItem));
                    (tag.Id, tag.Type, tag.Len, tag.Value) = (0x0112, 3, 2, [6, 0]);
                    image.SetPropertyItem(tag);
                }
                var path = Path.Combine(folder, name);
                image.Save(path, format);
                return path;
            }

            await OpenAsync(dgvPhong);
            Check(RowActions(Selected!).Any(a => a?.Text == "Ảnh phòng"), "Photo action");
            var room = (RoomListItem)Selected!;
            var service = Get<IRoomPhotoService>();
            using var form = Prepare(PhotoForm(room.Id, room.Code));
            while (form.Controls["lblSoAnh"]!.Text == "") await Task.Delay(20);
            Check(form.Controls["lblTrong"]!.Visible, "Empty photo message");
            capture(form, "AnhPhongTrong");
            await form.AddFilesAsync([Make("phong-ngang.png", 2400, 1200, Color.SteelBlue, ImageFormat.Png),
                Make("phong-doc.jpg", 2400, 1200, Color.SeaGreen, ImageFormat.Jpeg, true), Make("nho.bmp", 300, 200, Color.Peru, ImageFormat.Bmp)]);
            var photos = await service.GetAsync(room.Id);
            Check(photos.Count == 3 && photos[0] is { IsCover: true, Width: 1600, Height: 800 }, "Photo resize");
            Check(photos[1] is { Width: 800, Height: 1600 }, "Phone photo rotation");
            Check(photos[2] is { Width: 300, Height: 200 }, "Small photo enlarged");
            Check((await service.GetContentAsync(photos[0].Id))!.Length > photos[0].Thumbnail.Length, "Photo thumbnail");
            var list = (ListView)form.Controls["lvwAnh"]!;
            list.Items[1].Selected = true;
            ((AntdUI.Button)form.Controls["btnBia"]!).PerformClick();
            while (form.UseWaitCursor) await Task.Delay(20);
            Check((await service.GetAsync(room.Id))[0].Id == photos[1].Id && list.Items.Count == 3, "Change cover");
            capture(form, "AnhPhong");
            form.Close();

            var text = Path.Combine(folder, "gia.jpg");
            File.WriteAllText(text, "not an image");
            try { PhotoFile.Read(text); throw new Exception("Invalid photo accepted"); }
            catch (InvalidOperationException) { }

            // Mở form trong lúc bận như người dùng bấm Sửa: menu phải giữ nguyên màu.
            await OpenAsync(dgvPhong);
            busy = false;
            await RunAsync(async () =>
            {
                Check(pnlMenu.Enabled && btnPhong.Enabled, "Menu disabled while a form is open");
                capture(this, "MenuKhiMoForm");
                using var editor = Prepare((await EditorAsync(false))!);
                Check(editor.Controls["btnAnhPhong"]!.Visible, "Photo button in room editor");
                capture(editor, "FrmPhongSua");
                editor.Close();
            });
            test?.CheckWebsiteViews(room.Id, photos[1].Id);
            foreach (var photo in await service.GetAsync(room.Id)) Check((await service.RemoveAsync(photo.Id)).Success, "Remove photo");
            Check((await service.GetAsync(room.Id)).Count == 0, "Photos left");
            log.WriteLine("Room photos and menu colours OK");
        }
        finally { Directory.Delete(folder, true); }
    }
}
