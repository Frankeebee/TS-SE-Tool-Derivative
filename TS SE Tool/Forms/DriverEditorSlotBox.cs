using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace TS_SE_Tool
{
    /// <summary>司机编辑器的五格车库槽位；只负责呈现，不修改存档。</summary>
    internal sealed class DriverEditorSlotBox : Control
    {
        private bool hovered;

        internal DriverEditorSlotBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(64, 60);
            Cursor = Cursors.Hand;
        }

        internal DriverEditorSlot Slot { get; set; }
        internal bool IsSelected { get; set; }
        internal Image Icon { get; set; }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hovered = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            DriverEditorSlot slot = Slot;
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);

            bool locked = slot == null || slot.State == DriverEditorSlotState.Locked;
            using (SolidBrush background = new SolidBrush(IsSelected
                ? Color.FromArgb(234, 242, 253)
                : (locked ? Color.FromArgb(235, 235, 235) : Color.FromArgb(249, 249, 249))))
                graphics.FillRectangle(background, bounds);

            using (Pen border = new Pen(hovered || IsSelected
                ? Color.FromArgb(59, 125, 221) : Color.FromArgb(118, 118, 118), IsSelected ? 2f : 1f))
                graphics.DrawRectangle(border, bounds);

            if (Icon != null)
            {
                int size = Math.Min(38, Math.Min(Width - 18, Height - 10));
                Rectangle imageBounds = new Rectangle((Width - size) / 2, (Height - size) / 2 + 4, size, size);
                if (locked)
                {
                    using (ImageAttributes attributes = new ImageAttributes())
                    {
                        ColorMatrix matrix = new ColorMatrix();
                        matrix.Matrix33 = 0.72f;
                        attributes.SetColorMatrix(matrix);
                        graphics.DrawImage(Icon, imageBounds, 0, 0, Icon.Width, Icon.Height,
                            GraphicsUnit.Pixel, attributes);
                    }
                }
                else
                    graphics.DrawImage(Icon, imageBounds);
            }

            using (Font numberFont = new Font("Segoe UI", 7f))
            using (SolidBrush numberBrush = new SolidBrush(Color.DimGray))
                graphics.DrawString(slot == null ? "" : slot.Number.ToString(), numberFont,
                    numberBrush, new PointF(4, 2));

            if (slot != null && slot.IsCurrentDriver)
            {
                using (SolidBrush marker = new SolidBrush(Color.FromArgb(47, 111, 191)))
                    graphics.FillEllipse(marker, Width - 13, Height - 13, 7, 7);
            }

            if (IsSelected)
            {
                using (Pen check = new Pen(Color.FromArgb(47, 111, 191), 2f))
                {
                    check.StartCap = LineCap.Round;
                    check.EndCap = LineCap.Round;
                    graphics.DrawLine(check, Width - 18, 10, Width - 13, 15);
                    graphics.DrawLine(check, Width - 13, 15, Width - 7, 7);
                }
            }
        }
    }

    internal sealed class DriverEditorImages : IDisposable
    {
        internal static DriverEditorImages Load(FormMain mainForm)
        {
            DriverEditorImages images = new DriverEditorImages();
            if (mainForm == null)
                return images;

            images.skillIcons = mainForm.SkillImgS;
            images.barOff = mainForm.SkillImgSBG[0];
            images.barHover = mainForm.SkillImgSBG[1];
            images.barOn = mainForm.SkillImgSBG[3];
            images.adrIcons = mainForm.ADRImgS;
            images.adrGreyIcons = mainForm.ADRImgSGrey;
            string directory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "img", "UI");
            if (!File.Exists(Path.Combine(directory, "driver_slot_truck.png")))
                directory = Path.Combine(Directory.GetCurrentDirectory(), "img", "UI");
            images.truck = LoadImage(Path.Combine(directory, "driver_slot_truck.png"));
            images.driver = LoadImage(Path.Combine(directory, "driver_slot_driver.png"));
            images.both = LoadImage(Path.Combine(directory, "driver_slot_both.png"));
            images.locked = LoadImage(Path.Combine(directory, "driver_slot_lock.png"));
            return images;
        }

        private Image[] skillIcons, adrIcons, adrGreyIcons;
        private Image truck, driver, both, locked;
        internal Image barOff, barHover, barOn;
        private bool disposed;

        internal Image Skill(int slot)
        {
            return skillIcons != null && slot >= 0 && slot < skillIcons.Length ? skillIcons[slot] : null;
        }

        internal Image Adr(int index, bool grey)
        {
            Image[] source = grey ? adrGreyIcons : adrIcons;
            return source != null && index >= 0 && index < source.Length ? source[index] : null;
        }

        internal Image Slot(DriverEditorSlotState state)
        {
            switch (state)
            {
                case DriverEditorSlotState.Truck: return truck;
                case DriverEditorSlotState.Driver: return driver;
                case DriverEditorSlotState.TruckAndDriver: return both;
                case DriverEditorSlotState.Locked: return locked;
                default: return null;
            }
        }

        private static Image LoadImage(string path)
        {
            if (!File.Exists(path))
                return null;
            using (Image source = Image.FromFile(path))
                return new Bitmap(source);
        }

        public void Dispose()
        {
            if (disposed)
                return;
            disposed = true;
            if (truck != null) truck.Dispose();
            if (driver != null) driver.Dispose();
            if (both != null) both.Dispose();
            if (locked != null) locked.Dispose();
        }
    }
}
