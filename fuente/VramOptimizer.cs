// VRAM & RAM Optimizer by cloyenn
// Copyright (C) 2026 cloyenn
// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE.txt)
// Open-source PC Gaming & Multi-GPU/APU VRAM, RAM & Windows Optimizer (native Windows APIs).
// Compile with: powershell -NoProfile -ExecutionPolicy Bypass -File fuente\compilar.ps1 (.NET Framework 4 / C# 5).

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Management;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("VRAM & RAM Optimizer by cloyenn")]
[assembly: AssemblyProduct("VRAM & RAM Optimizer by cloyenn")]
[assembly: AssemblyCompany("cloyenn")]
[assembly: AssemblyCopyright("Copyright (C) 2026 cloyenn - GPL-3.0-or-later")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

class VramOptimizerForm : Form
{
    class DarkCol
    {
        public string Text;
        public int Width;
        public HorizontalAlignment Align;
    }

    class DarkCell
    {
        public string Text = "";
        public Color ForeColor = Color.FromArgb(244, 244, 246);
    }

    class DarkRow
    {
        public object Tag;
        public bool Selected;
        public readonly List<DarkCell> SubItems = new List<DarkCell>();
        public DarkRow() { }
        public DarkRow(string firstText) { SubItems.Add(new DarkCell { Text = firstText ?? "" }); }
        public string Text
        {
            get { return SubItems.Count > 0 ? SubItems[0].Text : ""; }
            set { if (SubItems.Count > 0) SubItems[0].Text = value ?? ""; else SubItems.Add(new DarkCell { Text = value ?? "" }); }
        }
        public void AddCell(string txt, Color col) { SubItems.Add(new DarkCell { Text = txt ?? "", ForeColor = col }); }
    }

    class DarkTableGrid : Control
    {
        public int HeaderHeight = 28;
        public int RowHeight = 26;
        public int FlexColIndex = 0;
        public bool ShowCheckboxes = false;
        public bool ShowSelectionAccent = false;
        public int SortCol = -1;
        public bool SortDesc = false;
        public Func<int, bool> CanSortColumn;
        public Func<int, bool> IsRowChecked;
        public Func<int, bool> IsRowProtected;
        public Func<int, bool> IsRowSelected;
        public Action<int> ColumnClicked;
        public Action<int, MouseEventArgs> RowMouseDown;
        public Action<int> SelectedIndexChanged;
        public Action SpacePressed;

        public readonly List<DarkCol> Columns = new List<DarkCol>();
        public readonly List<DarkRow> Items = new List<DarkRow>();
        public int HoverIndex = -1;
        public int FocusedIndex = -1;

        int topIndex = 0;
        int updateDepth = 0;
        bool draggingThumb = false;
        bool hoverThumb = false;
        int dragOffsetY = 0;

        Font hdrFont;
        SolidBrush brBg, brHdr, brTrack, brThumb, brThumbHov, brHoverRow, brChkEven, brChkOdd, brCbBg, brEmber;
        Pen penBorder, penRowLine, penChk, penCbProt, penCbChk, penCbNorm, penEmberLine;

        public DarkTableGrid()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            DoubleBuffered = true;
            BackColor = Color.FromArgb(22, 22, 27);
            ForeColor = Color.FromArgb(244, 244, 246);
            hdrFont = new Font(UiFont, 8f, FontStyle.Bold);
            brBg = new SolidBrush(Color.FromArgb(22, 22, 27));
            brHdr = new SolidBrush(Color.FromArgb(25, 25, 31));
            brTrack = new SolidBrush(Color.FromArgb(18, 18, 23));
            brThumb = new SolidBrush(Color.FromArgb(58, 58, 72));
            brThumbHov = new SolidBrush(Color.FromArgb(88, 88, 108));
            brHoverRow = new SolidBrush(Color.FromArgb(30, 30, 38));
            brChkEven = new SolidBrush(Color.FromArgb(31, 23, 21));
            brChkOdd = new SolidBrush(Color.FromArgb(36, 26, 22));
            brCbBg = new SolidBrush(Color.FromArgb(28, 28, 35));
            brEmber = new SolidBrush(Color.FromArgb(242, 104, 34));
            penBorder = new Pen(Color.FromArgb(38, 38, 46), 1f);
            penRowLine = new Pen(Color.FromArgb(30, 30, 38), 1f);
            penChk = new Pen(Color.FromArgb(14, 14, 16), 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            penCbProt = new Pen(Color.FromArgb(44, 44, 54), 1.25f);
            penCbChk = new Pen(Color.FromArgb(255, 128, 56), 1.25f);
            penCbNorm = new Pen(Color.FromArgb(78, 78, 94), 1.25f);
            penEmberLine = new Pen(Color.FromArgb(242, 104, 34), 2f);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (hdrFont != null) hdrFont.Dispose();
                if (brBg != null) brBg.Dispose();
                if (brHdr != null) brHdr.Dispose();
                if (brTrack != null) brTrack.Dispose();
                if (brThumb != null) brThumb.Dispose();
                if (brThumbHov != null) brThumbHov.Dispose();
                if (brHoverRow != null) brHoverRow.Dispose();
                if (brChkEven != null) brChkEven.Dispose();
                if (brChkOdd != null) brChkOdd.Dispose();
                if (brCbBg != null) brCbBg.Dispose();
                if (brEmber != null) brEmber.Dispose();
                if (penBorder != null) penBorder.Dispose();
                if (penRowLine != null) penRowLine.Dispose();
                if (penChk != null) penChk.Dispose();
                if (penCbProt != null) penCbProt.Dispose();
                if (penCbChk != null) penCbChk.Dispose();
                if (penCbNorm != null) penCbNorm.Dispose();
                if (penEmberLine != null) penEmberLine.Dispose();
            }
            base.Dispose(disposing);
        }

        public int VisibleRowCapacity { get { return Math.Max(1, (Height - HeaderHeight) / Math.Max(1, RowHeight)); } }
        public bool NeedsScrollbar { get { return Items.Count * RowHeight > Math.Max(0, Height - HeaderHeight); } }
        public int BodyWidth { get { return NeedsScrollbar ? Math.Max(0, Width - 12) : Width; } }
        public int TopIndex { get { return topIndex; } set { SetTopIndex(value); } }

        void SetTopIndex(int val)
        {
            int maxTop = Math.Max(0, Items.Count - VisibleRowCapacity);
            int clamped = Math.Max(0, Math.Min(maxTop, val));
            if (clamped != topIndex) { topIndex = clamped; if (updateDepth == 0) Invalidate(); }
        }

        public void BeginUpdate() { updateDepth++; }
        public void EndUpdate()
        {
            if (updateDepth > 0) updateDepth--;
            if (updateDepth == 0)
            {
                int maxTop = Math.Max(0, Items.Count - VisibleRowCapacity);
                if (topIndex > maxTop) topIndex = maxTop;
                UpdateFlexColumnWidth();
                Invalidate();
            }
        }

        public void UpdateFlexColumnWidth()
        {
            if (Columns.Count == 0 || FlexColIndex < 0 || FlexColIndex >= Columns.Count) return;
            int bw = BodyWidth;
            if (bw <= 0) return;
            int fixedW = 0;
            for (int i = 0; i < Columns.Count; i++) if (i != FlexColIndex) fixedW += Columns[i].Width;
            Columns[FlexColIndex].Width = Math.Max(110, bw - fixedW);
        }

        public void InvalidateRow(int index)
        {
            if (index < topIndex || index >= Items.Count) return;
            int y = HeaderHeight + (index - topIndex) * RowHeight;
            if (y >= Height) return;
            Invalidate(new Rectangle(0, y, BodyWidth, RowHeight));
        }

        public void EnsureVisible(int index)
        {
            if (index < 0 || index >= Items.Count) return;
            if (index < topIndex) SetTopIndex(index);
            else if (index >= topIndex + VisibleRowCapacity) SetTopIndex(index - VisibleRowCapacity + 1);
        }

        Rectangle GetScrollbarThumbRect()
        {
            int trackH = Math.Max(1, Height - HeaderHeight - 4);
            int total = Math.Max(1, Items.Count);
            int vis = Math.Max(1, VisibleRowCapacity);
            int thumbH = Math.Max(26, (int)Math.Round(trackH * ((double)vis / total)));
            thumbH = Math.Min(trackH, thumbH);
            int maxTop = Math.Max(1, total - vis);
            int thumbY = HeaderHeight + 2 + (int)Math.Round((trackH - thumbH) * ((double)topIndex / maxTop));
            return new Rectangle(Width - 9, thumbY, 6, thumbH);
        }

        int HitColumnHeader(int x)
        {
            int cx = 0;
            for (int i = 0; i < Columns.Count; i++)
            {
                int w = Columns[i].Width;
                if (x >= cx && x < cx + w) return i;
                cx += w;
            }
            return -1;
        }

        int HitRow(Point pt)
        {
            if (pt.Y < HeaderHeight || pt.X < 0 || pt.X >= BodyWidth) return -1;
            int idx = topIndex + (pt.Y - HeaderHeight) / Math.Max(1, RowHeight);
            return (idx >= 0 && idx < Items.Count) ? idx : -1;
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            int maxTop = Math.Max(0, Items.Count - VisibleRowCapacity);
            if (topIndex > maxTop) topIndex = maxTop;
            UpdateFlexColumnWidth();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!NeedsScrollbar) return;
            int delta = e.Delta > 0 ? -3 : 3;
            SetTopIndex(topIndex + delta);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (draggingThumb && NeedsScrollbar)
            {
                int trackH = Math.Max(1, Height - HeaderHeight - 4);
                var tr = GetScrollbarThumbRect();
                int movable = Math.Max(1, trackH - tr.Height);
                int relY = e.Y - (HeaderHeight + 2) - dragOffsetY;
                double ratio = Math.Max(0.0, Math.Min(1.0, (double)relY / movable));
                int maxTop = Math.Max(0, Items.Count - VisibleRowCapacity);
                SetTopIndex((int)Math.Round(ratio * maxTop));
                return;
            }

            if (NeedsScrollbar && e.X >= Width - 12 && e.Y >= HeaderHeight)
            {
                Cursor = Cursors.Default;
                bool ht = GetScrollbarThumbRect().Contains(e.Location);
                if (ht != hoverThumb) { hoverThumb = ht; Invalidate(new Rectangle(Width - 12, HeaderHeight, 12, Height - HeaderHeight)); }
                if (HoverIndex != -1) { int o = HoverIndex; HoverIndex = -1; InvalidateRow(o); }
                return;
            }
            if (hoverThumb) { hoverThumb = false; Invalidate(new Rectangle(Width - 12, HeaderHeight, 12, Height - HeaderHeight)); }

            if (e.Y < HeaderHeight && e.X < BodyWidth)
            {
                int ci = HitColumnHeader(e.X);
                bool sortable = ci >= 0 && (CanSortColumn == null || CanSortColumn(ci));
                Cursor = sortable ? Cursors.Hand : Cursors.Default;
                if (HoverIndex != -1) { int o = HoverIndex; HoverIndex = -1; InvalidateRow(o); }
                return;
            }

            Cursor = Cursors.Default;
            int idx = HitRow(e.Location);
            if (idx != HoverIndex)
            {
                int old = HoverIndex;
                HoverIndex = idx;
                InvalidateRow(old);
                InvalidateRow(HoverIndex);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverThumb) { hoverThumb = false; Invalidate(new Rectangle(Width - 12, HeaderHeight, 12, Height - HeaderHeight)); }
            if (HoverIndex != -1) { int old = HoverIndex; HoverIndex = -1; InvalidateRow(old); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button != MouseButtons.Left) return;

            if (NeedsScrollbar && e.X >= Width - 12 && e.Y >= HeaderHeight)
            {
                var tr = GetScrollbarThumbRect();
                if (tr.Contains(e.Location))
                {
                    draggingThumb = true;
                    dragOffsetY = e.Y - tr.Y;
                }
                else
                {
                    SetTopIndex(topIndex + (e.Y < tr.Y ? -VisibleRowCapacity : VisibleRowCapacity));
                }
                return;
            }

            if (e.Y < HeaderHeight)
            {
                int col = HitColumnHeader(e.X);
                if (col >= 0 && ColumnClicked != null) ColumnClicked(col);
                return;
            }

            int idx = HitRow(e.Location);
            if (idx >= 0)
            {
                FocusedIndex = idx;
                if (RowMouseDown != null) RowMouseDown(idx, e);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            draggingThumb = false;
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Up || keyData == Keys.Down || keyData == Keys.PageUp || keyData == Keys.PageDown || keyData == Keys.Home || keyData == Keys.End)
                return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space && SpacePressed != null) { SpacePressed(); e.Handled = true; return; }
            if (Items.Count == 0) return;
            int next = FocusedIndex;
            if (e.KeyCode == Keys.Down) next = Math.Min(Items.Count - 1, Math.Max(0, FocusedIndex + 1));
            else if (e.KeyCode == Keys.Up) next = Math.Max(0, FocusedIndex - 1);
            else if (e.KeyCode == Keys.PageDown) next = Math.Min(Items.Count - 1, Math.Max(0, FocusedIndex + VisibleRowCapacity));
            else if (e.KeyCode == Keys.PageUp) next = Math.Max(0, FocusedIndex - VisibleRowCapacity);
            else if (e.KeyCode == Keys.Home) next = 0;
            else if (e.KeyCode == Keys.End) next = Items.Count - 1;
            else return;

            if (next != FocusedIndex && next >= 0 && next < Items.Count)
            {
                int prev = FocusedIndex;
                FocusedIndex = next;
                EnsureVisible(next);
                InvalidateRow(prev);
                InvalidateRow(next);
                if (SelectedIndexChanged != null) SelectedIndexChanged(next);
            }
            e.Handled = true;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.FillRectangle(brBg, ClientRectangle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.FillRectangle(brBg, ClientRectangle);

            int bw = BodyWidth;
            // Paint fixed header across full width so no corner gap ever appears
            g.FillRectangle(brHdr, 0, 0, Width, HeaderHeight);
            g.DrawLine(penBorder, 0, HeaderHeight - 1, Width, HeaderHeight - 1);

            int hx = 0;
            for (int c = 0; c < Columns.Count; c++)
            {
                var col = Columns[c];
                var colRect = new Rectangle(hx, 0, col.Width, HeaderHeight);
                bool sorted = (c == SortCol);
                if (sorted)
                    g.DrawLine(penEmberLine, colRect.Left + 4, HeaderHeight - 1, colRect.Right - 4, HeaderHeight - 1);

                bool right = (col.Align == HorizontalAlignment.Right);
                int pad = col.Width <= 48 ? 4 : 8;
                Color tc = sorted ? Color.FromArgb(244, 244, 246) : Color.FromArgb(132, 132, 144);
                string hdrText = col.Text ?? "";

                if (sorted && !right && (CanSortColumn == null || CanSortColumn(c)))
                {
                    var arrowRect = new Rectangle(colRect.Right - 16, 0, 12, HeaderHeight);
                    var txtRect = new Rectangle(colRect.Left + pad, 0, Math.Max(0, colRect.Width - pad - 18), HeaderHeight);
                    TextRenderer.DrawText(g, hdrText, hdrFont, txtRect, tc, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    TextRenderer.DrawText(g, SortDesc ? "▼" : "▲", hdrFont, arrowRect, Color.FromArgb(242, 104, 34), TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
                }
                else
                {
                    if (sorted && right) hdrText = (SortDesc ? "▼ " : "▲ ") + hdrText;
                    int padL = right ? 2 : (col.Width <= 48 ? 4 : 8);
                    int padR = col.Width <= 48 ? 4 : 6;
                    var txtRect = new Rectangle(colRect.Left + padL, 0, Math.Max(0, colRect.Width - padL - padR), HeaderHeight);
                    TextRenderer.DrawText(g, hdrText, hdrFont, txtRect, tc,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix |
                        (right ? TextFormatFlags.Right : TextFormatFlags.Left));
                }
                hx += col.Width;
            }

            // Paint visible rows only (nothing below the last row: zero vertical grid lines!)
            g.SetClip(new Rectangle(0, HeaderHeight, bw, Math.Max(0, Height - HeaderHeight)));
            int maxDraw = Math.Min(Items.Count, topIndex + VisibleRowCapacity + 1);
            for (int r = topIndex; r < maxDraw; r++)
            {
                int ry = HeaderHeight + (r - topIndex) * RowHeight;
                var rowRect = new Rectangle(0, ry, bw, RowHeight);
                if (!e.ClipRectangle.IntersectsWith(rowRect)) continue;

                var item = Items[r];
                bool prot = IsRowProtected != null && IsRowProtected(r);
                bool chk = IsRowChecked != null && IsRowChecked(r);
                bool sel = IsRowSelected != null ? IsRowSelected(r) : item.Selected;
                bool hov = (r == HoverIndex);

                Brush rowBrush = (chk || sel)
                    ? (r % 2 == 0 ? brChkEven : brChkOdd)
                    : (hov ? brHoverRow : brBg);
                g.FillRectangle(rowBrush, rowRect);
                g.DrawLine(penRowLine, 0, ry + RowHeight - 1, bw, ry + RowHeight - 1);

                if (ShowSelectionAccent && sel)
                    g.FillRectangle(brEmber, 0, ry + 3, 3, Math.Max(0, RowHeight - 6));

                int cx = 0;
                for (int c = 0; c < Columns.Count; c++)
                {
                    var col = Columns[c];
                    var cellRect = new Rectangle(cx, ry, col.Width, RowHeight);
                    string cellText = c < item.SubItems.Count ? item.SubItems[c].Text : "";
                    Color cellColor = c < item.SubItems.Count ? item.SubItems[c].ForeColor : ForeColor;

                    if (c == 0 && ShowCheckboxes)
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        int cbSize = 14;
                        int cbX = cellRect.Left + 8;
                        int cbY = cellRect.Top + (RowHeight - cbSize) / 2;
                        var cbRect = new Rectangle(cbX, cbY, cbSize, cbSize);
                        using (var cbPath = MakeRoundPath(cbRect, 4))
                        {
                            g.FillPath(chk ? brEmber : brCbBg, cbPath);
                            g.DrawPath(prot ? penCbProt : (chk ? penCbChk : penCbNorm), cbPath);
                        }
                        if (chk)
                        {
                            g.DrawLines(penChk, new[]
                            {
                                new Point(cbX + 3, cbY + 7),
                                new Point(cbX + 6, cbY + 10),
                                new Point(cbX + 11, cbY + 4)
                            });
                        }
                        g.SmoothingMode = SmoothingMode.Default;

                        var txtRect = new Rectangle(cbX + cbSize + 8, ry, Math.Max(0, col.Width - (cbSize + 20)), RowHeight);
                        TextRenderer.DrawText(g, cellText, Font, txtRect, prot ? Color.FromArgb(118, 118, 130) : cellColor,
                            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    }
                    else
                    {
                        bool right = (col.Align == HorizontalAlignment.Right);
                        int padX = (c == Columns.Count - 1 && right) ? 6 : (col.Width <= 48 ? 4 : 7);
                        var txtRect = new Rectangle(cellRect.Left + padX, ry, Math.Max(0, col.Width - padX * 2), RowHeight);
                        TextRenderer.DrawText(g, cellText, Font, txtRect, cellColor,
                            TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix |
                            (right ? TextFormatFlags.Right : TextFormatFlags.Left));
                    }
                    cx += col.Width;
                }
            }
            g.ResetClip();

            if (NeedsScrollbar)
            {
                g.FillRectangle(brTrack, Width - 12, HeaderHeight, 12, Math.Max(0, Height - HeaderHeight));
                var thumb = GetScrollbarThumbRect();
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var tp = MakeRoundPath(thumb, 3))
                    g.FillPath((draggingThumb || hoverThumb) ? brThumbHov : brThumb, tp);
                g.SmoothingMode = SmoothingMode.Default;
            }
        }
    }

    static string PickUiFont()
    {
        try
        {
            using (var ifc = new InstalledFontCollection())
            {
                foreach (var ff in ifc.Families)
                {
                    if (string.Equals(ff.Name, "Segoe UI Variable Text", StringComparison.OrdinalIgnoreCase))
                        return ff.Name;
                }
            }
        }
        catch { }
        return "Segoe UI";
    }
    static readonly string UiFont = PickUiFont();

    static GraphicsPath MakeRoundPath(Rectangle r, int radius)
    {
        return MakeRoundPathF(new RectangleF(r.X, r.Y, r.Width, r.Height), radius);
    }

    static GraphicsPath MakeRoundPathF(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        if (r.Width <= 0f || r.Height <= 0f) return path;
        float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
        if (d <= 0.5f) { path.AddRectangle(r); return path; }
        path.AddArc(r.X, r.Y, d, d, 180f, 90f);
        path.AddArc(r.Right - d, r.Y, d, d, 270f, 90f);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0f, 90f);
        path.AddArc(r.X, r.Bottom - d, d, d, 90f, 90f);
        path.CloseFigure();
        return path;
    }

    static Color ResolveSurfaceBack(Control c)
    {
        Control cur = c != null ? c.Parent : null;
        while (cur != null)
        {
            var rp = cur as RoundPanel;
            if (rp != null) return rp.FillColor;
            if (cur.BackColor != Color.Transparent) return cur.BackColor;
            cur = cur.Parent;
        }
        return Color.FromArgb(16, 16, 20);
    }

    static void PaintOuterParentBg(Control c, Graphics g)
    {
        if (c.Parent != null && c.Parent.BackgroundImage != null)
        {
            g.DrawImage(c.Parent.BackgroundImage, c.ClientRectangle, c.Bounds, GraphicsUnit.Pixel);
            return;
        }
        using (var b = new SolidBrush(ResolveSurfaceBack(c)))
            g.FillRectangle(b, c.ClientRectangle);
    }

    class DoubleBufferedPanel : Panel
    {
        public DoubleBufferedPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
        }
    }

    class RoundPanel : Panel
    {
        public int Radius = 12;
        public Color FillColor = Color.FromArgb(22, 22, 27);
        public Color BorderColor = Color.FromArgb(38, 38, 46);
        public bool TopOrangeBar = false;

        public RoundPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
            BackColor = Color.FromArgb(22, 22, 27);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            PaintOuterParentBg(this, e.Graphics);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            PaintOuterParentBg(this, g);
            if (Width <= 3 || Height <= 3) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            var fillRc = new RectangleF(0.25f, 0.25f, Width - 1.5f, Height - 1.5f);
            var borderRc = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
            using (var fillPath = MakeRoundPathF(fillRc, Radius))
            using (var borderPath = MakeRoundPathF(borderRc, Radius))
            {
                using (var br = new SolidBrush(FillColor)) g.FillPath(br, fillPath);
                if (TopOrangeBar)
                {
                    var innerRc = new RectangleF(1f, 1f, Width - 3f, Height - 3f);
                    using (var innerPath = MakeRoundPathF(innerRc, Math.Max(1f, Radius - 1f)))
                    {
                        g.SetClip(innerPath);
                        using (var ab = new SolidBrush(Color.FromArgb(242, 104, 34)))
                            g.FillRectangle(ab, 0, 0, Width, 3);
                        g.ResetClip();
                    }
                }
                using (var pen = new Pen(BorderColor, 1f)) g.DrawPath(pen, borderPath);
            }
        }
    }

    class RoundBtn : Control
    {
        public int Radius = 8;
        public Color BgNormal = Color.FromArgb(32, 32, 39);
        public Color BgHover = Color.FromArgb(44, 44, 54);
        public Color FgColor = Color.FromArgb(244, 244, 246);
        public Color BorderColor = Color.FromArgb(48, 48, 58);
        public bool HasBorder = true;
        public bool UnderlineActive = false;
        public string VectorGlyph = null;
        bool hovered = false;
        bool pressed = false;

        public RoundBtn()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.StandardClick, true);
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            PaintOuterParentBg(this, e.Graphics);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            PaintOuterParentBg(this, g);
            if (Width <= 3 || Height <= 3) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color bg = !Enabled ? Color.FromArgb(26, 26, 32) : (pressed ? ControlPaint.Dark(BgNormal, 0.08f) : (hovered ? BgHover : BgNormal));
            Color fg = !Enabled ? Color.FromArgb(100, 100, 112) : FgColor;

            var fillRc = new RectangleF(0.25f, 0.25f, Width - 1.5f, Height - 1.5f);
            var borderRc = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
            using (var fillPath = MakeRoundPathF(fillRc, Radius))
            using (var borderPath = MakeRoundPathF(borderRc, Radius))
            {
                using (var br = new SolidBrush(bg)) g.FillPath(br, fillPath);
                if (HasBorder)
                {
                    using (var pen = new Pen(!Enabled ? Color.FromArgb(36, 36, 44) : BorderColor, 1f))
                        g.DrawPath(pen, borderPath);
                }
            }
            if (UnderlineActive)
            {
                using (var pen = new Pen(Color.FromArgb(242, 104, 34), 2.5f))
                    g.DrawLine(pen, 8, Height - 2, Width - 8, Height - 2);
            }
            if (!string.IsNullOrEmpty(VectorGlyph))
            {
                float cx = Width / 2f;
                float cy = Height / 2f;
                using (var pen = new Pen(fg, 1.45f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    if (VectorGlyph == "min")
                    {
                        g.DrawLine(pen, cx - 5f, cy + 0.5f, cx + 5f, cy + 0.5f);
                    }
                    else if (VectorGlyph == "max")
                    {
                        g.DrawRectangle(pen, cx - 4.5f, cy - 4.5f, 9f, 9f);
                    }
                    else if (VectorGlyph == "restore")
                    {
                        g.DrawRectangle(pen, cx - 5f, cy - 2.5f, 7f, 7f);
                        g.DrawLines(pen, new[] { new PointF(cx - 2.5f, cy - 2.5f), new PointF(cx - 2.5f, cy - 5f), new PointF(cx + 4.5f, cy - 5f), new PointF(cx + 4.5f, cy + 2f), new PointF(cx + 2f, cy + 2f) });
                    }
                    else if (VectorGlyph == "close")
                    {
                        g.DrawLine(pen, cx - 4.5f, cy - 4.5f, cx + 4.5f, cy + 4.5f);
                        g.DrawLine(pen, cx + 4.5f, cy - 4.5f, cx - 4.5f, cy + 4.5f);
                    }
                    else if (VectorGlyph == "refresh")
                    {
                        var arcRc = new RectangleF(cx - 5.5f, cy - 5.5f, 11f, 11f);
                        g.DrawArc(pen, arcRc, 35f, 275f);
                        g.DrawLines(pen, new[] { new PointF(cx + 1.5f, cy - 5.8f), new PointF(cx + 5.3f, cy - 4.8f), new PointF(cx + 4.0f, cy - 1.2f) });
                    }
                    else if (VectorGlyph == "globe")
                    {
                        float gx = string.IsNullOrEmpty(Text) ? cx : 15f;
                        float r = 5.8f;
                        g.DrawEllipse(pen, gx - r, cy - r, r * 2f, r * 2f);
                        g.DrawEllipse(pen, gx - 2.6f, cy - r, 5.2f, r * 2f);
                        g.DrawLine(pen, gx - r + 0.5f, cy, gx + r - 0.5f, cy);
                        g.DrawLine(pen, gx - 4.5f, cy - 3.0f, gx + 4.5f, cy - 3.0f);
                        g.DrawLine(pen, gx - 4.5f, cy + 3.0f, gx + 4.5f, cy + 3.0f);
                    }
                }
                if (!string.IsNullOrEmpty(Text))
                {
                    var txRc = new Rectangle(22, 0, Math.Max(10, Width - 26), Height);
                    TextRenderer.DrawText(g, Text, Font, txRc, fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
                return;
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    class ToggleSwitch : Control
    {
        bool isChecked;
        float animPos;
        System.Windows.Forms.Timer slideTimer;
        public event EventHandler CheckedChanged;

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            DoubleBuffered = true;
            Size = new Size(40, 22);
            Cursor = Cursors.Hand;
        }

        public bool Checked
        {
            get { return isChecked; }
            set
            {
                if (isChecked != value)
                {
                    isChecked = value;
                    animPos = isChecked ? 1f : 0f;
                    if (slideTimer != null) slideTimer.Stop();
                    Invalidate();
                    if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && slideTimer != null) { slideTimer.Dispose(); slideTimer = null; }
            base.Dispose(disposing);
        }

        public void PerformToggle()
        {
            OnClick(EventArgs.Empty);
        }

        protected override void OnClick(EventArgs e)
        {
            if (!Enabled) return;
            base.OnClick(e);

            isChecked = !isChecked;
            if (!IsHandleCreated)
            {
                animPos = isChecked ? 1f : 0f;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
                return;
            }

            if (slideTimer == null)
            {
                slideTimer = new System.Windows.Forms.Timer { Interval = 16 };
                slideTimer.Tick += delegate
                {
                    float target = isChecked ? 1f : 0f;
                    float step = 0.14f; // ~115-130ms smooth slide before updating action button
                    if (animPos < target) animPos = Math.Min(target, animPos + step);
                    else if (animPos > target) animPos = Math.Max(target, animPos - step);
                    Invalidate();
                    if (Math.Abs(animPos - target) < 0.001f)
                    {
                        animPos = target;
                        slideTimer.Stop();
                        if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
                    }
                };
            }
            slideTimer.Start();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            PaintOuterParentBg(this, e.Graphics);
        }

        static Color BlendColor(Color a, Color b, float t)
        {
            int r = (int)Math.Round(a.R + (b.R - a.R) * t);
            int g = (int)Math.Round(a.G + (b.G - a.G) * t);
            int bl = (int)Math.Round(a.B + (b.B - a.B) * t);
            return Color.FromArgb(Math.Max(0, Math.Min(255, r)), Math.Max(0, Math.Min(255, g)), Math.Max(0, Math.Min(255, bl)));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            PaintOuterParentBg(this, g);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            var rc = new RectangleF(1f, 1f, Width - 3f, Height - 3f);
            float t = IsHandleCreated ? animPos : (isChecked ? 1f : 0f);
            Color track = !Enabled
                ? Color.FromArgb(32, 32, 38)
                : BlendColor(Color.FromArgb(45, 45, 55), Color.FromArgb(242, 104, 34), t);
            using (var path = MakeRoundPathF(rc, rc.Height / 2f))
            using (var br = new SolidBrush(track))
                g.FillPath(br, path);

            float knobSize = rc.Height - 4f;
            float leftX = rc.Left + 2f;
            float rightX = rc.Right - knobSize - 2f;
            float kx = leftX + (rightX - leftX) * t;
            float ky = rc.Top + 2f;
            using (var kb = new SolidBrush(!Enabled ? Color.FromArgb(130, 130, 140) : Color.White))
                g.FillEllipse(kb, kx, ky, knobSize, knobSize);
        }
    }

    // VODKA-inspired Deep Carbon & Burnt Orange palette
    static readonly Color BgVoid      = Color.FromArgb(11, 11, 14);
    static readonly Color BgSidebar   = Color.FromArgb(15, 15, 19);
    static readonly Color BgCanvas    = Color.FromArgb(16, 16, 20);
    static readonly Color BgCard      = Color.FromArgb(22, 22, 27);
    static readonly Color BgCardAlt   = Color.FromArgb(27, 27, 33);
    static readonly Color BgHeaderCol = Color.FromArgb(25, 25, 31);
    static readonly Color BgHoverRow  = Color.FromArgb(33, 33, 41);
    static readonly Color BgCheckEven = Color.FromArgb(40, 25, 18);
    static readonly Color BgCheckOdd  = Color.FromArgb(45, 28, 20);
    static readonly Color BgTerminal  = Color.FromArgb(13, 13, 17);
    static readonly Color BorderCol   = Color.FromArgb(38, 38, 46);
    static readonly Color TextMain    = Color.FromArgb(244, 244, 246);
    static readonly Color TextSoft    = Color.FromArgb(168, 168, 178);
    static readonly Color TextMuted   = Color.FromArgb(118, 118, 130);
    static readonly Color Ember       = Color.FromArgb(242, 104, 34);
    static readonly Color EmberDark   = Color.FromArgb(224, 88, 22);
    static readonly Color EmberHover  = Color.FromArgb(255, 128, 56);
    static readonly Color EmberGlow   = Color.FromArgb(44, 25, 16);
    static readonly Color IceBlue     = Color.FromArgb(56, 189, 248);
    static readonly Color BtnSlate    = Color.FromArgb(32, 32, 39);
    static readonly Color Emerald     = Color.FromArgb(52, 211, 153);
    static readonly Color Amber       = Color.FromArgb(251, 191, 36);

    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")] static extern bool SpiGet(uint a, uint u, ref int pv, uint f);
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")] static extern bool SpiArr(uint a, uint u, int[] pv, uint f);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern int PdhOpenQuery(string ds, IntPtr ud, out IntPtr q);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern int PdhAddEnglishCounter(IntPtr q, string path, IntPtr ud, out IntPtr c);
    [DllImport("pdh.dll")] static extern int PdhCollectQueryData(IntPtr q);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern int PdhGetFormattedCounterArray(IntPtr c, uint fmt, ref uint sz, ref uint cnt, IntPtr buf);
    [DllImport("pdh.dll")] static extern int PdhGetFormattedCounterValue(IntPtr c, uint fmt, IntPtr type, out PDH_FMT_COUNTERVALUE val);
    [DllImport("pdh.dll")] static extern int PdhCloseQuery(IntPtr q);

    [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(ref Guid riid, out IntPtr ppFactory);
    [DllImport("ntdll.dll")] static extern int NtQuerySystemInformation(int SystemInformationClass, IntPtr SystemInformation, int SystemInformationLength, out int ReturnLength);
    [DllImport("ntdll.dll")] static extern int NtSetSystemInformation(int SystemInformationClass, IntPtr SystemInformation, int SystemInformationLength);
    [DllImport("ntdll.dll")] static extern int NtSetTimerResolution(uint DesiredResolution, bool SetResolution, out uint CurrentResolution);
    [DllImport("ntdll.dll")] static extern int NtQueryTimerResolution(out uint MinimumResolution, out uint MaximumResolution, out uint CurrentResolution);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);
    [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool CloseHandle(IntPtr hObject);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool SetProcessWorkingSetSizeEx(IntPtr hProcess, IntPtr dwMinimumWorkingSetSize, IntPtr dwMaximumWorkingSetSize, uint Flags);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool SetProcessInformation(IntPtr hProcess, int ProcessInformationClass, ref PROCESS_POWER_THROTTLING_STATE ProcessInformation, int ProcessInformationSize);
    [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHEmptyRecycleBinW(IntPtr hwnd, string pszRootPath, uint dwFlags);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHQueryRecycleBinW(string pszRootPath, ref SHQUERYRBINFO pSHQueryRBInfo);
    [DllImport("psapi.dll", SetLastError = true)] static extern bool GetPerformanceInfo(out PERFORMANCE_INFORMATION pPerformanceInformation, int size);
    [DllImport("advapi32.dll", SetLastError = true)] static extern bool OpenProcessToken(IntPtr ProcessHandle, uint DesiredAccess, out IntPtr TokenHandle);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool LookupPrivilegeValueW(string lpSystemName, string lpName, out LUID lpLuid);
    [DllImport("advapi32.dll", SetLastError = true)] static extern bool AdjustTokenPrivileges(IntPtr TokenHandle, bool DisableAllPrivileges, ref TOKEN_PRIVILEGES NewState, uint BufferLength, IntPtr PreviousState, IntPtr ReturnLength);

    [StructLayout(LayoutKind.Sequential)]
    struct PDH_FMT_COUNTERVALUE { public uint CStatus; public int pad; public long longValue; }

    [StructLayout(LayoutKind.Sequential)]
    struct LUID { public uint LowPart; public int HighPart; }

    [StructLayout(LayoutKind.Sequential)]
    struct TOKEN_PRIVILEGES { public uint PrivilegeCount; public LUID Luid; public uint Attributes; }

    [StructLayout(LayoutKind.Sequential)]
    struct PERFORMANCE_INFORMATION
    {
        public int cb;
        public UIntPtr CommitTotal;
        public UIntPtr CommitLimit;
        public UIntPtr CommitPeak;
        public UIntPtr PhysicalTotal;
        public UIntPtr PhysicalAvailable;
        public UIntPtr SystemCache;
        public UIntPtr KernelTotal;
        public UIntPtr KernelPaged;
        public UIntPtr KernelNonpaged;
        public UIntPtr PageSize;
        public uint HandleCount;
        public uint ProcessCount;
        public uint ThreadCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct SYSTEM_FILECACHE_INFORMATION
    {
        public UIntPtr CurrentSize;
        public UIntPtr PeakSize;
        public uint PageFaultCount;
        public UIntPtr MinimumWorkingSet;
        public UIntPtr MaximumWorkingSet;
        public UIntPtr CurrentSizeIncludingTransitionInPages;
        public UIntPtr PeakSizeIncludingTransitionInPages;
        public uint TransitionRePurposeCount;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MEMORY_COMBINE_INFORMATION_EX
    {
        public IntPtr Handle;
        public UIntPtr PagesCombined;
        public ulong Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct PROCESS_POWER_THROTTLING_STATE
    {
        public uint Version;
        public uint ControlMask;
        public uint StateMask;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct SHQUERYRBINFO
    {
        public int cbSize;
        public long i64Size;
        public long i64NumItems;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct PDH_ITEM { public IntPtr szName; public uint CStatus; public uint pad; public long longValue; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DXGI_ADAPTER_DESC1
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
        public uint VendorId;
        public uint DeviceId;
        public uint SubSysId;
        public uint Revision;
        public UIntPtr DedicatedVideoMemory;
        public UIntPtr DedicatedSystemMemory;
        public UIntPtr SharedSystemMemory;
        public long AdapterLuid;
        public uint Flags;
    }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate int EnumAdapters1Del(IntPtr factory, uint index, out IntPtr adapter);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate int GetDesc1Del(IntPtr adapter, out DXGI_ADAPTER_DESC1 desc);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate int QueryInterfaceDel(IntPtr obj, ref Guid riid, out IntPtr ppvObject);

    [StructLayout(LayoutKind.Sequential)]
    struct DXGI_QUERY_VIDEO_MEMORY_INFO
    {
        public ulong Budget;
        public ulong CurrentUsage;
        public ulong AvailableForReservation;
        public ulong CurrentReservation;
    }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate int QueryVideoMemoryInfoDel(IntPtr adapter3, uint nodeIndex, int memorySegmentGroup, out DXGI_QUERY_VIDEO_MEMORY_INFO info);

    class VramReserveLevel
    {
        public int Id;
        public string Title;
        public string ShortTag;
        public int? FragPct;
        public int? CapPct;
        public int FragDisp;
        public int CapDisp;
        public long ReserveMb;
        public long BudgetMb;
        public long GainMb;
        public double GainPct;
    }

    class VramReserveProfile
    {
        public long TotalMb;
        public bool IsIntegrated;
        public string TierName;
        public string ImpactNote;
        public long DefaultReserveMb;
        public long DefaultBudgetMb;
        public long MinSafeReserveMb;
        public readonly List<VramReserveLevel> Levels = new List<VramReserveLevel>();
    }

    [StructLayout(LayoutKind.Sequential)]
    struct SYSTEM_PROCESS_INFORMATION
    {
        public uint NextEntryOffset;
        public uint NumberOfThreads;
        public long WorkingSetPrivateSize;
        public uint HardFaultCount;
        public uint NumberOfThreadsHighWatermark;
        public ulong CycleTime;
        public long CreateTime;
        public long UserTime;
        public long KernelTime;
        public ushort ImageNameLength;
        public ushort ImageNameMaximumLength;
        public IntPtr ImageNameBuffer;
        public int BasePriority;
        public IntPtr UniqueProcessId;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    static readonly HashSet<string> WinSystemNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Idle", "System", "Registry", "Memory Compression", "Secure System", "smss", "csrss", "wininit", "winlogon",
        "services", "lsass", "svchost", "sihost", "ctfmon", "fontdrvhost", "dwm", "dllhost",
        "taskhostw", "conhost", "OpenConsole", "explorer", "LogonUI", "LockApp",
        "audiodg", "MsMpEng", "MpDefenderCoreService", "NisSrv", "SecurityHealthService", "SecurityHealthHost", "SecHealthUI",
        "WmiPrvSE", "dasHost", "spoolsv", "SearchIndexer", "backgroundTaskHost", "MoUsoCoreWorker", "UsoClient",
        "smartscreen", "UserOOBEBroker", "SystemSettings", "SystemSettingsBroker", "CredentialUIBroker", "consent",
        "CompPkgSrv", "PickerHost", "MusNotification", "MusNotificationUx", "DeviceCensus", "CompatTelRunner",
        "AggregatorHost", "unsecapp", "WUDFHost", "upfc", "tiworker", "TrustedInstaller", "PresentationFontCache",
        "sppsvc", "SgrmBroker", "uhssvc", "SettingSyncHost", "prevhost", "mobsync", "FileCoAuth",
        "GameBarFTServer", "GameBarPresenceWriter", "WindowsPackageManagerServer", "wsl", "wslservice", "vmmem",
        "VRAM Optimizer", "Modo Juego"
    };

    static readonly HashSet<string> Protegidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "VRAM Optimizer", "Modo Juego",
        "RuntimeBroker", "StartMenuExperienceHost", "ShellExperienceHost", "ShellHost", "ApplicationFrameHost",
        "SecurityHealthSystray", "nvcontainer", "NVDisplay.Container", "nvvsvc", "nvxdsync",
        "RadeonSoftware", "AMDRSServ", "cncmd", "atiesrxx", "atieclxx",
        "igfxCUIService", "igfxEM", "igfxHK", "igfxTray", "OneApp.IGCC.WinService", "IntelCpHDCPSvc",
        "RtkAudUService64", "RAVBg64", "NahimicService", "DolbyDAX2API",
        "EasyAntiCheat", "EasyAntiCheat_EOS", "BEService", "vgc", "vgk", "vgtray", "faceitclient", "faceitservice",
        "RiotClientServices", "RockstarService", "PlayStationPC",
        "vodka", "game_scarlett_master"
    };

    static readonly HashSet<string> MantenerPorDefecto = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "vodka-launcher", "steam", "EpicGamesLauncher", "Battle.net", "EADesktop", "UbisoftConnect",
        "GOGGalaxy", "Playnite.DesktopApp", "Heroic",
        "Antigravity", "Code", "devenv", "obs64", "obs32", "tailscale-ipn", "tailscaled",
        "WindowsTerminal", "powershell", "pwsh", "cmd",
        "lghub", "lghub_agent", "lghub_system_tray", "logioptionsplus", "RazerCentral", "iCUE", "streamdeck"
    };

    static readonly HashSet<string> BrowsersList = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "brave", "chrome", "msedge", "firefox", "opera", "opera_gx", "vivaldi", "arc"
    };

    static readonly HashSet<string> CefClientsList = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Discord", "Spotify", "WhatsApp", "WhatsApp.Root", "Telegram", "Slack", "Teams", "ms-teams", "steamwebhelper", "EpicWebHelper"
    };

    static readonly HashSet<string> OverlaysList = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "NVIDIA Overlay", "nvsphelper64", "GameBar", "steamwebhelper"
    };

    static readonly HashSet<string> RecomendadosCerrar = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "brave", "chrome", "msedge", "firefox", "opera", "opera_gx", "vivaldi", "arc",
        "Discord", "Spotify", "WhatsApp", "WhatsApp.Root", "Telegram", "Slack", "Teams", "ms-teams", "claude",
        "steamwebhelper", "EpicWebHelper", "Wallpaper32", "wallpaper64",
        "XboxPcApp", "XboxPcAppFT", "GameBar", "Widgets", "WidgetService",
        "CrossDeviceResume", "PhoneExperienceHost", "SearchHost", "TabTip", "TextInputHost",
        "Taskmgr", "NVIDIA Overlay", "nvsphelper64"
    };

    class AppRow
    {
        public string Name;
        public string Display;
        public double VramMb;
        public double RamMb;
        public int Count;
        public bool IsProtected;
        public bool IsActiveGame;
        public bool IsHeavy;
        public bool RecommendClose;
        public string StatusText;
    }

    class GpuInfo
    {
        public string Name;
        public string Vendor;
        public long DedicatedMb;
        public long SharedMb;
        public string LuidTag;
        public bool IsIntegrated;
    }

    enum TweakStatus { Applied, Pending, InfoOrSetting }

    class TweakEntry
    {
        public string Key;
        public int Order;
        public string Title;
        public TweakStatus Status;
        public string StatusLabel;
        public int Score;
        public int ImpactRank; // 4=Very High, 3=High, 2=Moderate, 1=Low
        public string SavingsLabel;
        public string DetailText;
        public string Pros;
        public string Contras;
        public bool CanApplyHkcu;
        public bool CanRevertHkcu;
        public string ExternalUri;
        public string ExternalLabel;
    }

    class TelemetrySnapshot
    {
        public double GpuUsedMb;
        public double WindowsVramMb;
        public double AppsCloseableVramMb;
        public double ProtectedVramMb;
        public double BrowserVramMb;
        public int BrowserCount;
        public double CefClientVramMb;
        public int CefClientCount;
        public int OverlayCount;
        public double OverlayVramMb;
        public double RamTotalGb;
        public double RamUsedGb;
        public double RamCacheGb;
        public double RamFreeGb;
        public string ActiveAppLabel;
        public double ActiveAppVramMb;
        public double ActiveAppRamMb;
        public double SelfVramMb;
        public double SelfRamMb;
        public List<AppRow> Rows;
    }

    static string langPref = "auto";
    static bool reopenForLanguage = false;
    readonly bool esEspanol;
    readonly int winBuildNumber;
    readonly bool isWin11;
    readonly string exeFilePath;
    readonly string carpeta;
    readonly string prefsPath;
    readonly string sesionPath;
    readonly HashSet<string> prefCerrar = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<string> prefMantener = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<int, string> wvOwnerCache = new Dictionary<int, string>();
    readonly List<GpuInfo> allGpus = new List<GpuInfo>();
    readonly object pdhLock = new object();
    IntPtr pdhQuery = IntPtr.Zero;
    IntPtr pdhProcCounter = IntPtr.Zero;
    IntPtr pdhProcSharedCounter = IntPtr.Zero;
    IntPtr pdhAdaptCounter = IntPtr.Zero;
    IntPtr pdhAdaptSharedCounter = IntPtr.Zero;
    IntPtr pdhRamStandbyNormal = IntPtr.Zero;
    IntPtr pdhRamStandbyReserve = IntPtr.Zero;

    string gpuNombre;
    string gpuVendor = "GPU";
    string gpuLuidTag = "";
    string gpuMemoryTypeLabel = "";
    long gpuTotalMb = 0;
    long gpuSharedMb = 0;
    bool gpuIsIntegrated = false;
    double gpuUsedMb = 0;
    double windowsVramMb = 0;
    double appsCloseableVramMb = 0;
    double protectedVramMb = 0;
    double ramTotalGb = 0;
    double ramUsedGb = 0;
    double ramCacheGb = 0;
    double ramFreeGb = 0;
    int lastExternalFgPid = 0;
    string lastExternalFgName = "";
    bool cacheSesionActiva = false;
    bool windowsOptimizado = false;
    string currentBootId = "";
    string exeSha256 = "--";
    TelemetrySnapshot lastSnapshot;

    int sortCol = 1;
    bool sortDesc = true;
    int tweakSortCol = 3; // 3 = Score (10->1)
    bool tweakSortDesc = true;
    int activeTab = 0;   // 0=Optimizer, 1=Windows & Game Tweaks, 2=Security & HKCU Help
    int tweaksSubTab = 0; // 0=Windows Internal, 1=In-Game Settings
    string selectedWinKey = "";
    string selectedGameKey = "";
    int isRefreshing = 0;
    bool pendingPreselect = false;
    bool hasAppliedInitialSelection = false;
    bool consoleHasRealOutput = false;
    System.Windows.Forms.Timer liveTimer;
    System.Windows.Forms.Timer animTimer;
    Control animControl;
    int animBaseX, animBaseY, animStep;
    const int AnimStepsTotal = 6;
    IntPtr privateMemBuf = IntPtr.Zero;
    int privateMemBufLen = 0;
    IntPtr pdhSharedMem = IntPtr.Zero;
    int pdhSharedMemLen = 0;
    int snapshotTickCount = 0;

    // Chrome & Top Nav Layout (VODKA style: no left sidebar)
    Panel pnlTopBar, pnlMainHost, pnlFooter;
    Panel pnlViewOpt, pnlViewTweaks, pnlViewSys, pnlViewSec;
    RoundBtn btnWinMin, btnWinMax, btnWinClose, btnLangGlobe;
    RoundBtn navOpt, navTweaks, navSys, navSec;
    RoundPanel pnlTopStatusPill;
    Label lblTitleBarText, lblTopStatusDot, lblTopStatusText;

    readonly List<string> lastRunLog = new List<string>();

    // Optimizador view (2-column VODKA grid)
    RoundPanel pnlLeftAppsCard, pnlSearchBox, pnlCardTelemetry, pnlCardActions, pnlCardConsole;
    Panel pnlVramBar, pnlRamBar, pnlActionSep;
    Label lblAppsCardTitle, lblAppsCardSub;
    Label lblVramTitle, lblGpuTotalInfo, lblWinVramPill, lblVramLegend, lblRamTitle, lblRamPc, lblRamSub, lblRamLegend;
    Label lblActionsTitle, lblConsoleTitle, lblToggleDeepTitle, lblToggleDeepSub, lblToggleForceTitle, lblToggleForceSub;
    TextBox txtFilter, txtLiveConsole;
    RoundBtn btnOptimizar, btnLimpiarRam, btnRestaurar, btnPreseleccion, btnGuardarPrefs, btnNada, btnRefrescar, btnExtraInfo;
    ToggleSwitch chkDeepRam, chkForzarWindows;
    DarkTableGrid lvApps;

    // Footer bar
    Label lblFooterVer, lblFooterMode, lblFooterStatus;

    // Tweaks view controls
    RoundPanel pnlTweakHeader, pnlTweakTableCard, pnlTweakDetailCard;
    RoundBtn subTabWin, subTabGame;
    Label lblTweakSummary, lblTweakGpuBadge, lblHkcuMiniHint;
    RoundBtn btnTweakRescan, btnTweakApplyAll, btnNewBackup;
    RoundBtn btnDetailApply, btnDetailRevert, btnDetailUri;
    DarkTableGrid lvTweaks;
    Label lblDetailTitle, lblDetailBadges, lblDetailWhy, lblDetailPros, lblDetailContras;

    // Security view controls (VODKA Seguridad style)
    RoundPanel pnlSecChecksCard, pnlSecRightCard;
    Label lblSecHdr, lblSecSub;
    Label lblSecMeta1Val, lblSecMeta3Val, lblSecMeta4Val;
    RoundBtn btnOpenFolder, btnCopySha, btnViewLicense;

    // System Mega-Optimizer Hub controls (tab 2)
    int sysSubTab = 0; // 0=Rendimiento, 1=Reserva VRAM, 2=Limpieza, 3=Red & Arranque, 4=Privacidad & Apps
    bool sysInitialized = false;
    int autoRamThresholdPct = 80;
    DateTime lastAutoRamUtc = DateTime.MinValue;
    DateTime lastAutoStandbyUtc = DateTime.MinValue;
    bool timerResActive = false;
    int lastEcoForegroundPid = 0;
    readonly HashSet<int> ecoQosPids = new HashSet<int>();
    RoundPanel pnlSysHeader;
    RoundBtn subSysPerf, subSysVram, subSysClean, subSysNet, subSysPriv;
    Label lblSysSummary, lblSysHeaderHint;
    Panel pnlSysPerf, pnlSysVram, pnlSysClean, pnlSysNet, pnlSysPriv;

    // System -> Windows VRAM Reserve (dynamic per-GPU DXGI budget)
    RoundPanel pnlSysVramInfo, pnlSysVramActions;
    Panel pnlDxgiLiveBar, pnlSysVramSep;
    Label lblVramGpuHead, lblVramDxgiText, lblVramDxgiSub, lblVramRegText, lblVramImpactNote, lblVramActSub, lblVramActionNote;
    RoundBtn btnVramLvl1, btnVramLvl2, btnVramLvl3, btnVramReset, btnVramRefresh;
    long dxgiLiveBudgetMb = 0;
    long dxgiLiveUsageMb = 0;
    bool vramNeedRebootBanner = false;

    // System -> Performance & Power
    RoundPanel pnlSysPerfLive, pnlSysPower;
    ToggleSwitch chkSysAutoRam, chkSysEcoQos, chkSysTimerRes, chkSysStandbyGuard;
    RoundBtn btnSysRamPct, btnPowerHigh, btnPowerBal, btnPowerUlt, btnHiberOff, btnHiberOn;
    Label lblSysAutoRamSub, lblSysEcoQosSub, lblSysTimerSub, lblSysStandbySub, lblSysLiveState;
    Label lblPowerPlanCur, lblHiberCur;
    Panel pnlSysPowerSep;

    // System -> Cleaner
    RoundPanel pnlSysCleanCard;
    DarkTableGrid lvSysClean;
    RoundBtn btnCleanScan, btnCleanMarkAll, btnCleanRun;
    Label lblCleanSub, lblCleanTotal;
    readonly HashSet<string> cleanCheckedSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "win_user_temp", "dx_cache", "nv_cache", "amd_cache", "thumbs", "recycle" };
    bool cleanScanning = false;

    // System -> Network & Startup
    RoundPanel pnlSysStartupCard, pnlSysNetCard;
    DarkTableGrid lvSysStartup;
    RoundBtn btnStartupRefresh, btnStartupToggle;
    Label lblStartupSub, lblNetAdapter, lblNetDns, lblTcpStatus, lblTcpDesc;
    RoundBtn btnDnsCf, btnDnsGgl, btnDnsQ9, btnDnsAuto, btnFlushDns, btnTcpApply, btnTcpRevert;
    Panel pnlNetSep;

    // System -> Privacy & Bloatware
    RoundPanel pnlSysPrivCard, pnlSysBloatCard;
    DarkTableGrid lvSysPriv, lvSysBloat;
    RoundBtn btnPrivApply, btnPrivRevert, btnBloatScan, btnBloatMarkAll, btnBloatRemove;
    Label lblPrivSub, lblBloatSub;
    readonly HashSet<string> bloatCheckedSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    bool bloatScanning = false;

    // In-App Rounded Modal (zero Windows MessageBox popups)
    Panel pnlModalOverlay, pnlModalBodyHost;
    RoundPanel pnlModalCard;
    Label lblModalTitle, lblModalBody;
    RoundBtn btnModalOk, btnModalAlt, btnModalCancel;
    Action modalOkAct, modalAltAct, modalCancelAct;

    Process proc;
    readonly List<AppRow> allLoadedRows = new List<AppRow>();
    readonly List<TweakEntry> winTweaks = new List<TweakEntry>();
    readonly List<TweakEntry> gameTweaks = new List<TweakEntry>();
    readonly HashSet<string> checkedSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    readonly string[] colBaseTitles;

    string T(string es, string en) { return esEspanol ? es : en; }

    static bool ResolveEsEspanol(string pref)
    {
        if (string.Equals(pref, "es", StringComparison.OrdinalIgnoreCase)) return true;
        if (string.Equals(pref, "en", StringComparison.OrdinalIgnoreCase)) return false;
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("es", StringComparison.OrdinalIgnoreCase);
    }

    static string ReadLangPrefFromDisk(string baseDir)
    {
        try
        {
            string p = Path.Combine(baseDir, "preferencias-programas.json");
            if (!File.Exists(p)) return "auto";
            foreach (string line in File.ReadAllLines(p, Encoding.UTF8))
            {
                if (line.StartsWith("lang=", StringComparison.OrdinalIgnoreCase))
                {
                    string v = line.Substring(5).Trim().ToLowerInvariant();
                    if (v == "es" || v == "en" || v == "auto") return v;
                }
            }
        }
        catch { }
        return "auto";
    }

    VramOptimizerForm()
    {
        exeFilePath = typeof(VramOptimizerForm).Assembly.Location;
        carpeta = Path.GetDirectoryName(exeFilePath) ?? AppDomain.CurrentDomain.BaseDirectory;
        langPref = ReadLangPrefFromDisk(carpeta);
        esEspanol = ResolveEsEspanol(langPref);
        winBuildNumber = ReadBuildNumber();
        isWin11 = winBuildNumber >= 22000;
        prefsPath = Path.Combine(carpeta, "preferencias-programas.json");
        sesionPath = Path.Combine(carpeta, "estado-sesion.json");
        gpuNombre = T("GPU principal", "Primary GPU");
        colBaseTitles = new[]
        {
            T("Programa", "Program"),
            "VRAM",
            "RAM",
            T("Estado", "Status"),
            T("Procesos", "Processes")
        };

        Text = "VRAM & RAM Optimizer by cloyenn";
        try { Icon = Icon.ExtractAssociatedIcon(exeFilePath); } catch { }
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        DoubleBuffered = true;
        BackColor = BgVoid;
        ForeColor = TextMain;
        Font = new Font(UiFont, 9f);
        ClientSize = new Size(1060, 760);
        MinimumSize = new Size(1010, 650);
        StartPosition = FormStartPosition.CenterScreen;

        // --- VODKA-style Top Navigation Header ---
        pnlTopBar = new Panel { BackColor = BgVoid, Location = new Point(0, 0), Height = 54 };
        pnlTopBar.Paint += new PaintEventHandler(PaintTopBar);
        pnlTopBar.MouseDown += new MouseEventHandler(OnTitleMouseDown);
        pnlTopBar.DoubleClick += delegate { ToggleMaximize(); };

        lblTitleBarText = new Label
        {
            Text = "VRAM & RAM Optimizer by cloyenn", Font = new Font(UiFont, 10f, FontStyle.Bold),
            ForeColor = TextMain, BackColor = BgVoid, AutoSize = true, UseMnemonic = false, Location = new Point(58, 17)
        };
        lblTitleBarText.MouseDown += new MouseEventHandler(OnTitleMouseDown);

        navOpt    = MakeTopNavBtn(T("OPTIMIZADOR", "OPTIMIZER"), 0);
        navTweaks = MakeTopNavBtn(T("AJUSTES", "TWEAKS"), 1);
        navSys    = MakeTopNavBtn(T("SISTEMA", "SYSTEM"), 2);
        navSec    = MakeTopNavBtn(T("SEGURIDAD", "SECURITY"), 3);
        navOpt.Click    += delegate { SwitchTab(0); };
        navTweaks.Click += delegate { SwitchTab(1); };
        navSys.Click    += delegate { SwitchTab(2); };
        navSec.Click    += delegate { SwitchTab(3); };

        pnlTopStatusPill = new RoundPanel { Radius = 8, FillColor = BgCard, BorderColor = BorderCol, Size = new Size(148, 28) };
        lblTopStatusDot = new Label
        {
            Text = "●", Font = new Font(UiFont, 8.5f), ForeColor = TextMuted, BackColor = Color.Transparent,
            AutoSize = true, Location = new Point(10, 6)
        };
        lblTopStatusText = new Label
        {
            Text = T("Windows normal", "Default Windows"), Font = new Font(UiFont, 8.25f, FontStyle.Bold),
            ForeColor = TextSoft, BackColor = Color.Transparent, AutoSize = true, UseMnemonic = false,
            Location = new Point(25, 6)
        };
        pnlTopStatusPill.Controls.AddRange(new Control[] { lblTopStatusDot, lblTopStatusText });

        btnLangGlobe = new RoundBtn
        {
            Text = esEspanol ? "ES" : "EN",
            Font = new Font(UiFont, 8f, FontStyle.Bold),
            Radius = 8, BgNormal = BgCard, BgHover = BgCardAlt, FgColor = IceBlue,
            BorderColor = BorderCol, HasBorder = true, VectorGlyph = "globe",
            Size = new Size(52, 28)
        };
        btnLangGlobe.Click += delegate { MostrarSelectorIdiomaModal(); };

        btnWinClose = MakeChromeBtn("", Color.FromArgb(185, 38, 48), Color.White, "close");
        btnWinMax   = MakeChromeBtn("", BgCardAlt, TextMain, "max");
        btnWinMin   = MakeChromeBtn("", BgCardAlt, TextMain, "min");
        btnWinClose.Click += delegate { Close(); };
        btnWinMax.Click   += delegate { ToggleMaximize(); };
        btnWinMin.Click   += delegate { WindowState = FormWindowState.Minimized; };

        pnlTopBar.Controls.AddRange(new Control[]
        {
            lblTitleBarText, navOpt, navTweaks, navSys, navSec, btnLangGlobe, pnlTopStatusPill, btnWinMin, btnWinMax, btnWinClose
        });

        // --- Main Content Host ---
        pnlMainHost = new Panel { BackColor = BgCanvas };

        pnlViewOpt    = new Panel { BackColor = Color.Transparent };
        pnlViewTweaks = new Panel { BackColor = Color.Transparent, Visible = false };
        pnlViewSys    = new Panel { BackColor = Color.Transparent, Visible = false };
        pnlViewSec    = new Panel { BackColor = Color.Transparent, Visible = false };

        BuildOptimizerView();
        BuildTweaksView();
        BuildSystemView();
        BuildSecurityView();
        BuildModalOverlay();

        // --- Bottom Footer Bar (VODKA style) ---
        pnlFooter = new Panel { BackColor = BgVoid, Height = 54 };
        pnlFooter.Paint += new PaintEventHandler(PaintFooterBar);

        lblFooterVer = new Label
        {
            Text = "v1.1", Font = new Font(UiFont, 8.75f, FontStyle.Bold),
            ForeColor = TextSoft, BackColor = BgVoid, AutoSize = true, Location = new Point(18, 9)
        };
        lblFooterMode = new Label
        {
            Text = T("Cambios solo en tu usuario (HKCU)", "User settings only (HKCU)"),
            Font = new Font(UiFont, 7.75f), ForeColor = TextMuted, BackColor = BgVoid, AutoSize = true, Location = new Point(18, 27)
        };
        lblFooterStatus = new Label
        {
            Text = "",
            Font = new Font(UiFont, 8.75f, FontStyle.Bold), ForeColor = TextMain, BackColor = BgVoid,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(220, 17), Size = new Size(460, 20)
        };
        btnOptimizar = new RoundBtn
        {
            Text = T("▶  OPTIMIZAR VRAM + RAM", "▶  OPTIMIZE VRAM + RAM"),
            Font = new Font(UiFont, 9.5f, FontStyle.Bold), Radius = 10,
            BgNormal = Ember, BgHover = EmberHover, FgColor = Color.FromArgb(14, 14, 16), HasBorder = false,
            Size = new Size(242, 36)
        };
        btnOptimizar.Click += delegate { EjecutarOptimizar(); };
        pnlFooter.Controls.AddRange(new Control[] { lblFooterVer, lblFooterMode, lblFooterStatus, btnOptimizar });

        pnlMainHost.Controls.AddRange(new Control[] { pnlViewOpt, pnlViewTweaks, pnlViewSys, pnlViewSec, pnlModalOverlay });
        Controls.AddRange(new Control[] { pnlTopBar, pnlMainHost, pnlFooter });

        Resize += delegate { Colocar(); };
        CargarPreferencias();
        ActualizarTitulosColumnas();
        SwitchTab(0);
        Colocar();
        ActualizarEstado();

        DetectarGpuHardware();
        ActualizarPanelGpu();
        RecalcularTweaksDinamicos();
        SolicitarRefrescoAsync(true, false);

        ThreadPool.QueueUserWorkItem(delegate
        {
            string b = ObtenerBootId();
            string h = CalcularSha256Actual();
            string memExtra = DetectarTipoMemoriaWmi();
            try
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke((Action)(() =>
                    {
                        if (IsDisposed) return;
                        currentBootId = b;
                        exeSha256 = h;
                        if (!string.IsNullOrEmpty(memExtra)) gpuMemoryTypeLabel = memExtra;
                        ActualizarEstado();
                        ActualizarPanelGpu();
                        RecalcularTweaksDinamicos();
                        ActualizarVistaSeguridad();
                    }));
                }
            }
            catch { }
        });

        liveTimer = new System.Windows.Forms.Timer { Interval = 3000 };
        liveTimer.Tick += delegate
        {
            RastrearAppEnPrimerPlano();
            ProcesarOptimizadoresEnVivo();
            if (!Visible || WindowState == FormWindowState.Minimized || proc != null || activeTab != 0) return;
            SolicitarRefrescoAsync(false, false);
        };
        liveTimer.Start();
    }

    int ReadBuildNumber()
    {
        try
        {
            object v = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuildNumber", "0");
            int b;
            if (v != null && int.TryParse(v.ToString(), out b)) return b;
        }
        catch { }
        return 0;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            int dark = 1;
            DwmSetWindowAttribute(Handle, 20, ref dark, 4);
            int round = 2;
            DwmSetWindowAttribute(Handle, 33, ref round, 4);
        }
        catch { }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using (var pen = new Pen(BorderCol, 1))
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    protected override void WndProc(ref Message m)
    {
        const int WM_NCHITTEST = 0x84;
        const int grip = 6;
        if (m.Msg == WM_NCHITTEST && WindowState == FormWindowState.Normal)
        {
            base.WndProc(ref m);
            Point pt = PointToClient(new Point((int)(m.LParam.ToInt64() & 0xFFFF), (int)((m.LParam.ToInt64() >> 16) & 0xFFFF)));
            if (pt.X <= grip && pt.Y <= grip) { m.Result = (IntPtr)13; return; }
            if (pt.X >= Width - grip && pt.Y <= grip) { m.Result = (IntPtr)14; return; }
            if (pt.X <= grip && pt.Y >= Height - grip) { m.Result = (IntPtr)16; return; }
            if (pt.X >= Width - grip && pt.Y >= Height - grip) { m.Result = (IntPtr)17; return; }
            if (pt.X <= grip) { m.Result = (IntPtr)10; return; }
            if (pt.X >= Width - grip) { m.Result = (IntPtr)11; return; }
            if (pt.Y <= grip) { m.Result = (IntPtr)12; return; }
            if (pt.Y >= Height - grip) { m.Result = (IntPtr)15; return; }
            return;
        }
        base.WndProc(ref m);
    }

    void OnTitleMouseDown(object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            ReleaseCapture();
            SendMessage(Handle, 0xA1, 0x2, 0);
        }
    }

    void ToggleMaximize()
    {
        WindowState = (WindowState == FormWindowState.Maximized) ? FormWindowState.Normal : FormWindowState.Maximized;
        if (btnWinMax != null)
        {
            btnWinMax.VectorGlyph = (WindowState == FormWindowState.Maximized) ? "restore" : "max";
            btnWinMax.Invalidate();
        }
    }

    void BuildOptimizerView()
    {
        // Left Column: Open Programs Card
        pnlLeftAppsCard = new RoundPanel { Radius = 12, FillColor = BgCard, BorderColor = BorderCol };
        lblAppsCardTitle = new Label
        {
            Text = T("Programas abiertos", "Running programs"), Font = new Font(UiFont, 11f, FontStyle.Bold),
            ForeColor = TextMain, BackColor = Color.Transparent, AutoSize = true, UseMnemonic = false, Location = new Point(16, 14)
        };
        lblAppsCardSub = new Label
        {
            Text = T("Marca los que quieras cerrar antes de jugar · Los juegos y la app en uso están protegidos",
                     "Check apps to close before gaming · Active games and foreground app are protected"),
            Font = new Font(UiFont, 8f), ForeColor = TextMuted, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 36), Size = new Size(400, 16)
        };

        btnPreseleccion = MakePillBtn(T("Seleccionar automáticamente", "Auto-select"), EmberGlow, EmberHover, 16, 60, 158, 28);
        btnPreseleccion.BorderColor = Color.FromArgb(148, 68, 28);
        btnNada         = MakePillBtn(T("Desmarcar", "Clear"), BtnSlate, TextSoft, 180, 60, 82, 28);
        btnGuardarPrefs = MakePillBtn(T("Guardar", "Save"), BtnSlate, TextSoft, 268, 60, 66, 28);
        btnExtraInfo    = MakePillBtn(T("¿Cómo funciona?", "How it works"), BtnSlate, Amber, 340, 60, 110, 28);

        pnlSearchBox = new RoundPanel { Radius = 8, FillColor = BgCardAlt, BorderColor = BorderCol, Size = new Size(120, 28) };
        txtFilter = new TextBox
        {
            BackColor = BgCardAlt, ForeColor = TextMain, BorderStyle = BorderStyle.None,
            Font = new Font(UiFont, 8.75f), Location = new Point(10, 6), Size = new Size(100, 18)
        };
        SetCueBanner(txtFilter, T("Buscar...", "Search..."));
        txtFilter.TextChanged += delegate { ReconstruirListaFiltrada(true); };
        pnlSearchBox.Controls.Add(txtFilter);

        btnRefrescar = MakePillBtn("", BtnSlate, IceBlue, 482, 60, 30, 28);
        btnRefrescar.VectorGlyph = "refresh";

        btnPreseleccion.Click += delegate { AplicarPreseleccion(); };
        btnNada.Click         += delegate { MarcarTodos(false); };
        btnGuardarPrefs.Click += delegate { GuardarPreferencias(); };
        btnExtraInfo.Click    += delegate { MostrarInfoExtraDialog(); };
        btnRefrescar.Click    += delegate { SolicitarRefrescoAsync(false, true); };

        lvApps = new DarkTableGrid
        {
            Location = new Point(12, 96), Size = new Size(560, 420),
            HeaderHeight = 28, RowHeight = 26, FlexColIndex = 0,
            ShowCheckboxes = true, ShowSelectionAccent = false,
            Font = new Font(UiFont, 8.5f),
            Anchor = AnchorStyles.Top | AnchorStyles.Left
        };
        lvApps.Columns.Add(new DarkCol { Text = colBaseTitles[0], Width = 198, Align = HorizontalAlignment.Left });
        lvApps.Columns.Add(new DarkCol { Text = colBaseTitles[1], Width = 84, Align = HorizontalAlignment.Right });
        lvApps.Columns.Add(new DarkCol { Text = colBaseTitles[2], Width = 78, Align = HorizontalAlignment.Right });
        lvApps.Columns.Add(new DarkCol { Text = colBaseTitles[3], Width = 138, Align = HorizontalAlignment.Left });
        lvApps.Columns.Add(new DarkCol { Text = colBaseTitles[4], Width = 92, Align = HorizontalAlignment.Right });

        lvApps.IsRowProtected = delegate(int idx)
        {
            if (idx < 0 || idx >= lvApps.Items.Count) return false;
            var r = lvApps.Items[idx].Tag as AppRow;
            return r != null && r.IsProtected;
        };
        lvApps.IsRowChecked = delegate(int idx)
        {
            if (idx < 0 || idx >= lvApps.Items.Count) return false;
            var r = lvApps.Items[idx].Tag as AppRow;
            return r != null && !r.IsProtected && checkedSet.Contains(r.Name);
        };
        lvApps.RowMouseDown = delegate(int idx, MouseEventArgs me) { ToggleAppRowAt(idx); };
        lvApps.SpacePressed = delegate { if (lvApps.FocusedIndex >= 0) ToggleAppRowAt(lvApps.FocusedIndex); };
        lvApps.ColumnClicked = delegate(int col) { OnAppsColumnClick(col); };

        pnlLeftAppsCard.Controls.AddRange(new Control[]
        {
            lblAppsCardTitle, lblAppsCardSub,
            btnPreseleccion, btnNada, btnGuardarPrefs, btnExtraInfo, pnlSearchBox, btnRefrescar, lvApps
        });

        // Right Column Card 1: Telemetry (VRAM + RAM + Color legends)
        pnlCardTelemetry = new RoundPanel { Radius = 12, FillColor = BgCard, BorderColor = BorderCol };

        lblVramTitle = new Label
        {
            Text = "VRAM", Font = new Font(UiFont, 9.25f, FontStyle.Bold),
            ForeColor = TextMain, BackColor = Color.Transparent, AutoSize = true, Location = new Point(16, 14)
        };
        lblGpuTotalInfo = new Label
        {
            Text = "-- / -- MB", Font = new Font(UiFont, 8.5f, FontStyle.Bold),
            ForeColor = Amber, BackColor = Color.Transparent, AutoSize = false, UseMnemonic = false,
            Size = new Size(220, 18), TextAlign = ContentAlignment.MiddleRight, Location = new Point(110, 14)
        };
        pnlVramBar = new Panel { BackColor = BgCard, Size = new Size(316, 9), Location = new Point(16, 36) };
        pnlVramBar.Paint += new PaintEventHandler(PaintVramMeter);
        lblWinVramPill = new Label
        {
            Text = T("Win: -- MB · Apps: -- MB · Libre: -- GB", "Win: -- MB · Apps: -- MB · Free: -- GB"),
            Font = new Font(UiFont, 7.75f), ForeColor = TextSoft, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 50), Size = new Size(316, 15)
        };
        lblVramLegend = new Label
        {
            Text = T("Naranja: Windows · Amarillo: Apps · Libre: en GB", "Orange: Windows · Yellow: Apps · Free: in GB"),
            Font = new Font(UiFont, 7.25f), ForeColor = TextMuted, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 66), Size = new Size(316, 14)
        };

        lblRamTitle = new Label
        {
            Text = "RAM", Font = new Font(UiFont, 9.25f, FontStyle.Bold),
            ForeColor = TextMain, BackColor = Color.Transparent, AutoSize = true, Location = new Point(16, 90)
        };
        lblRamPc = new Label
        {
            Text = "-- / -- GB", Font = new Font(UiFont, 8.5f, FontStyle.Bold),
            ForeColor = IceBlue, BackColor = Color.Transparent, AutoSize = false, UseMnemonic = false,
            Size = new Size(220, 18), TextAlign = ContentAlignment.MiddleRight, Location = new Point(110, 90)
        };
        pnlRamBar = new Panel { BackColor = BgCard, Size = new Size(316, 9), Location = new Point(16, 112) };
        pnlRamBar.Paint += new PaintEventHandler(PaintRamMeter);
        lblRamSub = new Label
        {
            Text = T("Disponible: -- GB (-- libre + -- en espera)", "Available: -- GB (-- free + -- standby)"),
            Font = new Font(UiFont, 7.75f), ForeColor = Color.FromArgb(150, 224, 188), BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 126), Size = new Size(316, 15)
        };
        lblRamLegend = new Label
        {
            Text = T("Azul: en uso · Verde: RAM disponible (libre + espera)", "Blue: in use · Green: ready for games (free + standby)"),
            Font = new Font(UiFont, 7.25f), ForeColor = Color.FromArgb(106, 178, 144), BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 142), Size = new Size(316, 14)
        };

        pnlCardTelemetry.Controls.AddRange(new Control[]
        {
            lblVramTitle, lblGpuTotalInfo, pnlVramBar, lblWinVramPill, lblVramLegend,
            lblRamTitle, lblRamPc, pnlRamBar, lblRamSub, lblRamLegend
        });

        // Right Column Card 2: Quick Actions & Toggles
        pnlCardActions = new RoundPanel { Radius = 12, FillColor = BgCard, BorderColor = BorderCol };
        lblActionsTitle = new Label
        {
            Text = T("Acciones rápidas", "Quick actions"), Font = new Font(UiFont, 10f, FontStyle.Bold),
            ForeColor = TextMain, BackColor = Color.Transparent, AutoSize = true, Location = new Point(16, 12)
        };

        btnLimpiarRam = MakePillBtn(T("Limpiar solo RAM (sin cerrar apps)", "Clean RAM only (keep apps)"), Color.FromArgb(18, 60, 78), IceBlue, 16, 38, 316, 34);
        btnLimpiarRam.BorderColor = Color.FromArgb(30, 100, 130);
        btnLimpiarRam.Font = new Font(UiFont, 8.75f, FontStyle.Bold);
        btnLimpiarRam.Click += delegate { EjecutarLimpiarSoloRam(); };

        btnRestaurar = MakePillBtn(T("Restaurar Windows (fondo y efectos)", "Restore Windows (wallpaper & FX)"), BtnSlate, TextMain, 16, 78, 316, 34);
        btnRestaurar.Font = new Font(UiFont, 8.75f, FontStyle.Bold);
        btnRestaurar.Click += delegate { Ejecutar("restaurar.ps1", ""); };

        pnlActionSep = new Panel { BackColor = BorderCol, Height = 1, Location = new Point(16, 122), Size = new Size(316, 1) };

        lblToggleDeepTitle = new Label
        {
            Text = T("Limpieza profunda de RAM", "Deep RAM cache clean"),
            Font = new Font(UiFont, 8.5f, FontStyle.Bold), ForeColor = TextMain, BackColor = Color.Transparent,
            AutoSize = true, Location = new Point(16, 132)
        };
        lblToggleDeepSub = new Label
        {
            Text = T("Vacía caché de espera (pide Admin)", "Purges standby cache (asks Admin)"),
            Font = new Font(UiFont, 7.5f), ForeColor = TextMuted, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, Location = new Point(16, 149), Size = new Size(256, 15)
        };
        chkDeepRam = new ToggleSwitch { Location = new Point(290, 134) };
        chkDeepRam.CheckedChanged += delegate { ActualizarTextosEstado(); };
        lblToggleDeepTitle.Cursor = lblToggleDeepSub.Cursor = Cursors.Hand;
        lblToggleDeepTitle.Click += delegate { chkDeepRam.PerformToggle(); };
        lblToggleDeepSub.Click   += delegate { chkDeepRam.PerformToggle(); };

        lblToggleForceTitle = new Label
        {
            Text = T("Forzar reinicio visual", "Force visual refresh"),
            Font = new Font(UiFont, 8.5f, FontStyle.Bold), ForeColor = TextMain, BackColor = Color.Transparent,
            AutoSize = true, Location = new Point(16, 172)
        };
        lblToggleForceSub = new Label
        {
            Text = T("Reaplica ajustes y reinicia Explorador", "Reapplies tweaks & restarts Explorer"),
            Font = new Font(UiFont, 7.5f), ForeColor = TextMuted, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 190), Size = new Size(256, 17)
        };
        chkForzarWindows = new ToggleSwitch { Location = new Point(290, 176), Checked = true };
        chkForzarWindows.CheckedChanged += delegate { ActualizarTextosEstado(); };
        lblToggleForceTitle.Cursor = lblToggleForceSub.Cursor = Cursors.Hand;
        lblToggleForceTitle.Click += delegate { chkForzarWindows.PerformToggle(); };
        lblToggleForceSub.Click   += delegate { chkForzarWindows.PerformToggle(); };

        pnlCardActions.Controls.AddRange(new Control[]
        {
            lblActionsTitle, btnLimpiarRam, btnRestaurar, pnlActionSep,
            lblToggleDeepTitle, lblToggleDeepSub, chkDeepRam,
            lblToggleForceTitle, lblToggleForceSub, chkForzarWindows
        });

        // Right Column Card 3: Live Activity Console right below the action buttons
        pnlCardConsole = new RoundPanel { Radius = 12, FillColor = BgCard, BorderColor = BorderCol };
        lblConsoleTitle = new Label
        {
            Text = T("Actividad en vivo", "Live console"), Font = new Font(UiFont, 8.5f, FontStyle.Bold),
            ForeColor = TextSoft, BackColor = Color.Transparent, AutoSize = true, Location = new Point(14, 10)
        };
        txtLiveConsole = new TextBox
        {
            Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, WordWrap = true,
            BackColor = BgTerminal, ForeColor = TextMuted, BorderStyle = BorderStyle.None,
            Font = new Font("Consolas", 8f), Location = new Point(12, 30), Size = new Size(320, 100),
            Text = T("Aquí verás todo lo que haga la aplicación tras optimizar o limpiar.",
                     "Here you will see everything the app does after optimizing or cleaning.")
        };
        txtLiveConsole.HandleCreated += delegate { try { SetWindowTheme(txtLiveConsole.Handle, "DarkMode_Explorer", null); } catch { } };
        pnlCardConsole.Controls.AddRange(new Control[] { lblConsoleTitle, txtLiveConsole });

        pnlViewOpt.Controls.AddRange(new Control[] { pnlLeftAppsCard, pnlCardTelemetry, pnlCardActions, pnlCardConsole });
    }

    void BuildTweaksView()
    {
        pnlTweakHeader = new RoundPanel { Radius = 12, FillColor = BgCard, BorderColor = BorderCol };

        subTabWin  = new RoundBtn { Text = T("Windows (tu cuenta HKCU)", "Windows (HKCU user)"), Font = new Font("Segoe UI Semibold", 9.25f), Radius = 6, BgNormal = Color.Transparent, BgHover = BgCardAlt, FgColor = TextMain, HasBorder = false, UnderlineActive = true, Location = new Point(16, 10), Size = new Size(194, 30) };
        subTabGame = new RoundBtn { Text = T("En el juego", "In-Game Guide"), Font = new Font("Segoe UI Semibold", 9.25f), Radius = 6, BgNormal = Color.Transparent, BgHover = BgCardAlt, FgColor = TextMuted, HasBorder = false, UnderlineActive = false, Location = new Point(216, 10), Size = new Size(124, 30) };
        subTabWin.Click  += delegate { SwitchTweaksSubTab(0); };
        subTabGame.Click += delegate { SwitchTweaksSubTab(1); };

        btnTweakRescan   = MakePillBtn(T("Comprobar", "Re-scan"), BtnSlate, IceBlue, 440, 11, 92, 28);
        btnTweakApplyAll = MakePillBtn(T("Aplicar todos", "Apply all"), EmberDark, Color.White, 538, 11, 108, 28);
        btnTweakApplyAll.HasBorder = false;
        btnNewBackup     = MakePillBtn(T("Guardar copia", "Save backup"), BtnSlate, TextSoft, 652, 11, 108, 28);

        lblTweakSummary = new Label
        {
            Text = T("Comprobando sistema...", "Scanning Windows..."),
            Font = new Font("Segoe UI Semibold", 9f), ForeColor = Emerald, BackColor = Color.Transparent,
            AutoSize = true, UseMnemonic = false, Location = new Point(18, 48)
        };
        lblTweakGpuBadge = new Label
        {
            Text = "", Font = new Font(UiFont, 8.25f), ForeColor = TextMuted, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(18, 70), Size = new Size(400, 17)
        };
        lblHkcuMiniHint = new Label
        {
            Text = T("HKCU = solo cambia tu usuario (reversible)", "HKCU = your Windows user only (reversible)"),
            Font = new Font("Segoe UI", 8f), ForeColor = TextMuted, BackColor = Color.Transparent,
            AutoSize = true, UseMnemonic = false, Location = new Point(440, 70)
        };

        btnTweakRescan.Click   += delegate { SolicitarRefrescoAsync(false, false); RecalcularTweaksDinamicos(); };
        btnTweakApplyAll.Click += delegate { Ejecutar("optimizar.ps1", "-SoloAjustes"); };
        btnNewBackup.Click     += delegate
        {
            if (windowsOptimizado)
            {
                ShowInAppNotice(
                    T("Copia base", "Baseline backup"),
                    T("Windows está optimizado ahora mismo. Pulsa primero 'Restaurar Windows' antes de guardar una nueva copia base.",
                      "Windows is currently optimized. Click 'Restore Windows' first before saving a new baseline backup."));
                return;
            }
            SwitchTab(0);
            Ejecutar("optimizar.ps1", "-NuevaFoto -SoloAjustes");
        };

        pnlTweakHeader.Controls.AddRange(new Control[]
        {
            subTabWin, subTabGame, btnTweakRescan, btnTweakApplyAll, btnNewBackup,
            lblTweakSummary, lblTweakGpuBadge, lblHkcuMiniHint
        });

        pnlTweakTableCard = new RoundPanel { Radius = 12, FillColor = BgCard, BorderColor = BorderCol };
        lvTweaks = new DarkTableGrid
        {
            Location = new Point(12, 10), Size = new Size(760, 320),
            HeaderHeight = 28, RowHeight = 28, FlexColIndex = 1,
            ShowCheckboxes = false, ShowSelectionAccent = true,
            Font = new Font(UiFont, 8.75f),
            Anchor = AnchorStyles.Top | AnchorStyles.Left
        };
        lvTweaks.Columns.Add(new DarkCol { Text = "#", Width = 44, Align = HorizontalAlignment.Right });
        lvTweaks.Columns.Add(new DarkCol { Text = "", Width = 340, Align = HorizontalAlignment.Left });
        lvTweaks.Columns.Add(new DarkCol { Text = "", Width = 126, Align = HorizontalAlignment.Left });
        lvTweaks.Columns.Add(new DarkCol { Text = "", Width = 68, Align = HorizontalAlignment.Right });
        lvTweaks.Columns.Add(new DarkCol { Text = "", Width = 168, Align = HorizontalAlignment.Left });
        lvTweaks.CanSortColumn = delegate(int col) { return col > 0; };
        lvTweaks.IsRowSelected = delegate(int idx)
        {
            if (idx < 0 || idx >= lvTweaks.Items.Count) return false;
            var tw = lvTweaks.Items[idx].Tag as TweakEntry;
            string selKey = tweaksSubTab == 0 ? selectedWinKey : selectedGameKey;
            return lvTweaks.Items[idx].Selected || (tw != null && tw.Key == selKey);
        };
        lvTweaks.RowMouseDown = delegate(int idx, MouseEventArgs me) { SelectTweakRowAt(idx); };
        lvTweaks.SelectedIndexChanged = delegate(int idx) { SelectTweakRowAt(idx); };
        lvTweaks.ColumnClicked = delegate(int col) { OnTweaksColumnClick(col); };
        pnlTweakTableCard.Controls.Add(lvTweaks);

        pnlTweakDetailCard = new RoundPanel { Radius = 12, FillColor = BgCard, BorderColor = BorderCol };
        lblDetailTitle = new Label
        {
            Text = "", Font = new Font("Segoe UI Semibold", 10f),
            ForeColor = TextMain, BackColor = Color.Transparent, AutoSize = false, AutoEllipsis = true,
            UseMnemonic = false, Location = new Point(16, 12), Size = new Size(460, 22)
        };
        btnDetailApply  = MakePillBtn(T("Aplicar", "Apply"), EmberDark, Color.White, 514, 10, 104, 26);
        btnDetailApply.HasBorder = false;
        btnDetailRevert = MakePillBtn(T("Revertir", "Revert"), BtnSlate, TextSoft, 624, 10, 104, 26);
        btnDetailUri    = MakePillBtn(T("Abrir en Windows", "Open in Windows"), BtnSlate, IceBlue, 588, 10, 140, 26);
        btnDetailApply.Visible = btnDetailRevert.Visible = btnDetailUri.Visible = false;

        btnDetailApply.Click  += delegate { EjecutarAccionTweak(false); };
        btnDetailRevert.Click += delegate { EjecutarAccionTweak(true); };
        btnDetailUri.Click    += delegate { AbrirUriTweak(); };

        lblDetailBadges = new Label
        {
            Text = "", Font = new Font("Segoe UI Semibold", 8.25f), ForeColor = Amber, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 36), Size = new Size(760, 18)
        };
        lblDetailWhy = new Label
        {
            Text = "", Font = new Font("Segoe UI", 8.5f), ForeColor = IceBlue, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 58), Size = new Size(760, 28)
        };
        lblDetailPros = new Label
        {
            Text = "", Font = new Font("Segoe UI", 8.5f), ForeColor = Emerald, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 88), Size = new Size(760, 28)
        };
        lblDetailContras = new Label
        {
            Text = "", Font = new Font("Segoe UI", 8.5f), ForeColor = TextSoft, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 118), Size = new Size(760, 28)
        };

        pnlTweakDetailCard.Controls.AddRange(new Control[]
        {
            lblDetailTitle, btnDetailApply, btnDetailRevert, btnDetailUri,
            lblDetailBadges, lblDetailWhy, lblDetailPros, lblDetailContras
        });

        pnlViewTweaks.Controls.AddRange(new Control[] { pnlTweakHeader, pnlTweakTableCard, pnlTweakDetailCard });
    }

    class CleanItemRow
    {
        public string Id;
        public string Name;
        public string Detail;
        public string SizeText;
        public string StatusText;
        public long SizeBytes;
        public bool NeedsAdmin;
    }

    class StartupItemRow
    {
        public string Id;
        public string Name;
        public string Origin;
        public string RawValue;
        public bool IsReg;
        public bool Enabled;
    }

    class PrivItemRow
    {
        public string Id;
        public string Name;
        public string Scope;
        public bool NeedsAdmin;
        public bool Applied;
    }

    class BloatItemRow
    {
        public string Package;
        public string Display;
        public string StatusText;
    }

    readonly List<CleanItemRow> sysCleanRows = new List<CleanItemRow>();
    readonly List<StartupItemRow> sysStartupRows = new List<StartupItemRow>();
    readonly List<PrivItemRow> sysPrivRows = new List<PrivItemRow>();
    readonly List<BloatItemRow> sysBloatRows = new List<BloatItemRow>();

    void AddLiveSysRow(RoundPanel parent, int y, string title, string sub, out ToggleSwitch sw, out Label lblSub, bool addSep)
    {
        var lt = new Label
        {
            Text = title, Font = new Font(UiFont, 9.25f, FontStyle.Bold),
            ForeColor = TextMain, BackColor = Color.Transparent, AutoSize = true, UseMnemonic = false,
            Location = new Point(16, y)
        };
        lblSub = new Label
        {
            Text = sub, Font = new Font(UiFont, 7.9f),
            ForeColor = TextMuted, BackColor = Color.Transparent, AutoSize = false, AutoEllipsis = true, UseMnemonic = false,
            Location = new Point(16, y + 20), Size = new Size(420, 32), Tag = "sys_live_sub"
        };
        var ts = new ToggleSwitch { Location = new Point(470, y + 8), Tag = "sys_live_sw" };
        lt.Click += delegate { ts.PerformToggle(); };
        lblSub.Click += delegate { ts.PerformToggle(); };
        parent.Controls.AddRange(new Control[] { lt, lblSub, ts });
        if (addSep)
        {
            var sep = new Panel { BackColor = BorderCol, Height = 1, Location = new Point(16, y + 58), Size = new Size(480, 1), Tag = "sys_live_sep" };
            parent.Controls.Add(sep);
        }
        sw = ts;
    }

    void BuildSystemView()
    {
        pnlSysHeader = new RoundPanel { Radius = 12, FillColor = BgCard, BorderColor = BorderCol };

        subSysPerf  = new RoundBtn { Text = T("Rendimiento", "Performance"), Font = new Font("Segoe UI Semibold", 9.1f), Radius = 6, BgNormal = Color.Transparent, BgHover = BgCardAlt, FgColor = TextMain, HasBorder = false, UnderlineActive = true, Location = new Point(14, 10), Size = new Size(108, 28) };
        subSysVram  = new RoundBtn { Text = T("Reserva VRAM", "VRAM Reserve"), Font = new Font("Segoe UI Semibold", 9.1f), Radius = 6, BgNormal = Color.Transparent, BgHover = BgCardAlt, FgColor = TextMuted, HasBorder = false, UnderlineActive = false, Location = new Point(126, 10), Size = new Size(116, 28) };
        subSysClean = new RoundBtn { Text = T("Limpieza & Disco", "Cleaner & GPU"), Font = new Font("Segoe UI Semibold", 9.1f), Radius = 6, BgNormal = Color.Transparent, BgHover = BgCardAlt, FgColor = TextMuted, HasBorder = false, UnderlineActive = false, Location = new Point(246, 10), Size = new Size(134, 28) };
        subSysNet   = new RoundBtn { Text = T("Red & Arranque", "Network & Startup"), Font = new Font("Segoe UI Semibold", 9.1f), Radius = 6, BgNormal = Color.Transparent, BgHover = BgCardAlt, FgColor = TextMuted, HasBorder = false, UnderlineActive = false, Location = new Point(384, 10), Size = new Size(132, 28) };
        subSysPriv  = new RoundBtn { Text = T("Privacidad & Apps", "Privacy & Apps"), Font = new Font("Segoe UI Semibold", 9.1f), Radius = 6, BgNormal = Color.Transparent, BgHover = BgCardAlt, FgColor = TextMuted, HasBorder = false, UnderlineActive = false, Location = new Point(520, 10), Size = new Size(138, 28) };

        subSysPerf.Click  += delegate { SwitchSysSubTab(0); };
        subSysVram.Click  += delegate { SwitchSysSubTab(1); };
        subSysClean.Click += delegate { SwitchSysSubTab(2); };
        subSysNet.Click   += delegate { SwitchSysSubTab(3); };
        subSysPriv.Click  += delegate { SwitchSysSubTab(4); };

        lblSysHeaderHint = new Label
        {
            Text = T("Open Source GPL-3.0 · 0 procesos extra", "Open Source GPL-3.0 · 0 background apps"),
            Font = new Font("Segoe UI", 8f), ForeColor = TextMuted, BackColor = Color.Transparent,
            AutoSize = true, UseMnemonic = false, Location = new Point(670, 15)
        };
        lblSysSummary = new Label
        {
            Text = T("Herramientas nativas para RAM, Reserva VRAM, limpieza GPU, energía, red y privacidad en un único panel ligero.",
                     "Native tools for RAM, VRAM Reserve, GPU cleanup, power, network & privacy in one lightweight panel."),
            Font = new Font("Segoe UI", 8.5f), ForeColor = IceBlue, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 48), Size = new Size(760, 20)
        };
        pnlSysHeader.Controls.AddRange(new Control[] { subSysPerf, subSysVram, subSysClean, subSysNet, subSysPriv, lblSysHeaderHint, lblSysSummary });

        // --- Sub-tab 0: Performance & Power ---
        pnlSysPerf = new Panel { BackColor = Color.Transparent };
        pnlSysPerfLive = new RoundPanel { Radius = 12, FillColor = BgCard, BorderColor = BorderCol };
        var lblPerfTitle = new Label
        {
            Text = T("Optimizadores en vivo (sin cerrar apps)", "Live background optimizers (keep apps open)"),
            Font = new Font(UiFont, 10.5f, FontStyle.Bold), ForeColor = TextMain, BackColor = Color.Transparent,
            AutoSize = true, Location = new Point(16, 14)
        };
        pnlSysPerfLive.Controls.Add(lblPerfTitle);

        AddLiveSysRow(pnlSysPerfLive, 48,
            T("Auto-limpieza inteligente de RAM", "Smart Auto-RAM cleaner"),
            T("Recorta RAM dormida en 2º plano al superar este % de uso (pulsa 'Si RAM > ...' para cambiar 75/80/85%).",
              "Trims dormant background RAM when usage passes this % (click 'If RAM > ...' to switch 75/80/85%)."),
            out chkSysAutoRam, out lblSysAutoRamSub, true);

        btnSysRamPct = MakePillBtn(T("Si RAM > 80%", "If RAM > 80%"), BtnSlate, IceBlue, 348, 52, 108, 24);
        btnSysRamPct.Click += delegate
        {
            autoRamThresholdPct = autoRamThresholdPct == 80 ? 85 : (autoRamThresholdPct == 85 ? 75 : 80);
            btnSysRamPct.Text = string.Format(T("Si RAM > {0}%", "If RAM > {0}%"), autoRamThresholdPct);
            ActualizarEstadoLiveSistema();
        };
        pnlSysPerfLive.Controls.Add(btnSysRamPct);

        AddLiveSysRow(pnlSysPerfLive, 114,
            T("Prioridad CPU al juego · EcoQoS (EnergyStar)", "Game CPU Priority · EcoQoS (EnergyStar)"),
            T("Pone navegadores, Discord y clientes en 2º plano en Efficiency Mode al usar apps pesadas.",
              "Puts background browsers/Discord in Efficiency Mode while foreground games run."),
            out chkSysEcoQos, out lblSysEcoQosSub, true);

        AddLiveSysRow(pnlSysPerfLive, 180,
            T("Baja latencia · Temporizador 0.5 ms (ISLC)", "Low-latency Timer 0.5 ms (ISLC)"),
            T("Fija el reloj de Windows a ~0.5 ms mientras la app esté abierta. Se restaura al cerrar.",
              "Sets Windows timer resolution to ~0.5 ms while open. Automatically restores on exit."),
            out chkSysTimerRes, out lblSysTimerSub, true);

        AddLiveSysRow(pnlSysPerfLive, 246,
            T("Guardia Standby (< 1.0 GB RAM libre)", "Standby Guard (< 1.0 GB free RAM)"),
            T("Vacía memoria en espera si quedan <1 GB libres (sin ventanas UAC en partida).",
              "Cleans standby cache if free physical RAM drops under 1 GB (no mid-game UAC)."),
            out chkSysStandbyGuard, out lblSysStandbySub, false);

        chkSysAutoRam.CheckedChanged += delegate { ActualizarEstadoLiveSistema(); };
        chkSysEcoQos.CheckedChanged  += delegate { if (!chkSysEcoQos.Checked) RestaurarEcoQosTodos(); else AplicarEcoQosEnSegundoPlano(); ActualizarEstadoLiveSistema(); };
        chkSysTimerRes.CheckedChanged += delegate { if (chkSysTimerRes.Checked) AplicarTimerResolucion(); else RestaurarTimerResolucion(); ActualizarEstadoLiveSistema(); };
        chkSysStandbyGuard.CheckedChanged += delegate { ActualizarEstadoLiveSistema(); };

        lblSysLiveState = new Label
        {
            Text = "", Font = new Font("Consolas", 8f), ForeColor = Emerald, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 326), Size = new Size(460, 18)
        };
        pnlSysPerfLive.Controls.Add(lblSysLiveState);

        pnlSysPower = new RoundPanel { Radius = 12, FillColor = BgCard, BorderColor = BorderCol };
        var lblPwrTitle = new Label
        {
            Text = T("Plan de Energía e Hibernación", "Power Plan & Hibernation"),
            Font = new Font(UiFont, 10.5f, FontStyle.Bold), ForeColor = TextMain, BackColor = Color.Transparent,
            AutoSize = true, UseMnemonic = false, Location = new Point(16, 14)
        };
        lblPowerPlanCur = new Label
        {
            Text = T("Plan actual: comprobando...", "Active plan: checking..."),
            Font = new Font("Segoe UI Semibold", 8.75f), ForeColor = IceBlue, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 42), Size = new Size(300, 18)
        };
        btnPowerHigh = MakePillBtn(T("Alto rendimiento", "High Performance"), Color.FromArgb(20, 62, 78), IceBlue, 16, 68, 300, 32);
        btnPowerBal  = MakePillBtn(T("Equilibrado (por defecto)", "Balanced (Default)"), BtnSlate, TextMain, 16, 106, 300, 32);
        btnPowerUlt  = MakePillBtn(T("Máximo rendimiento (Admin)", "Ultimate Performance (Admin)"), EmberGlow, EmberHover, 16, 144, 300, 32);
        pnlSysPowerSep = new Panel { BackColor = BorderCol, Height = 1, Location = new Point(16, 188), Size = new Size(300, 1) };
        lblHiberCur = new Label
        {
            Text = T("Hibernación SSD (hiberfil.sys): comprobando...", "SSD Hibernation (hiberfil.sys): checking..."),
            Font = new Font("Segoe UI", 8.25f), ForeColor = TextSoft, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 198), Size = new Size(300, 34)
        };
        btnHiberOff = MakePillBtn(T("Desactivar hibernación · libera GB (Admin)", "Disable hibernation · free GB (Admin)"), Color.FromArgb(20, 58, 42), Emerald, 16, 238, 300, 32);
        btnHiberOn  = MakePillBtn(T("Reactivar hibernación (Admin)", "Re-enable hibernation (Admin)"), BtnSlate, TextSoft, 16, 276, 300, 32);

        btnPowerHigh.Click += delegate { EjecutarSysAccionConRefresco("power", "high", !IsRunningAsAdmin(), delegate { ActualizarPanelEnergiaAsync(); }); };
        btnPowerBal.Click  += delegate { EjecutarSysAccionConRefresco("power", "bal",  !IsRunningAsAdmin(), delegate { ActualizarPanelEnergiaAsync(); }); };
        btnPowerUlt.Click  += delegate { EjecutarSysAccionConRefresco("power", "ult",  true, delegate { ActualizarPanelEnergiaAsync(); }); };
        btnHiberOff.Click  += delegate { EjecutarSysAccionConRefresco("hiber", "off",  true, delegate { ActualizarPanelEnergiaAsync(); }); };
        btnHiberOn.Click   += delegate { EjecutarSysAccionConRefresco("hiber", "on",   true, delegate { ActualizarPanelEnergiaAsync(); }); };

        pnlSysPower.Controls.AddRange(new Control[]
        {
            lblPwrTitle, lblPowerPlanCur, btnPowerHigh, btnPowerBal, btnPowerUlt,
            pnlSysPowerSep, lblHiberCur, btnHiberOff, btnHiberOn
        });
        pnlSysPerf.Controls.AddRange(new Control[] { pnlSysPerfLive, pnlSysPower });

        // --- Sub-tab 1: Cleaner & GPU Shader Cache ---
        pnlSysClean = new Panel { BackColor = Color.Transparent, Visible = false };
        pnlSysCleanCard = new RoundPanel { Radius = 12, FillColor = BgCard, BorderColor = BorderCol };
        var lblCleanTitle = new Label
        {
            Text = T("Limpiador rápido (Temp y Caché GPU)", "Quick Temp & GPU Cache Cleaner"),
            Font = new Font(UiFont, 10.5f, FontStyle.Bold), ForeColor = TextMain, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 12), Size = new Size(460, 22), Tag = "sys_clean_title"
        };
        lblCleanSub = new Label
        {
            Text = T("Borra temporales y caché de shaders sin tocar documentos ni partidas guardadas.",
                     "Deletes temp files and shader caches safely without touching documents or save files."),
            Font = new Font(UiFont, 8f), ForeColor = TextMuted, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 36), Size = new Size(460, 18)
        };
        btnCleanScan    = MakePillBtn(T("Calcular tamaño", "Scan sizes"), BtnSlate, IceBlue, 520, 14, 118, 30);
        btnCleanMarkAll = MakePillBtn(T("Marcar todas", "Select all"), BtnSlate, TextSoft, 644, 14, 104, 30);
        btnCleanRun     = MakePillBtn(T("Limpiar marcadas", "Clean selected"), EmberDark, Color.White, 754, 14, 134, 30);
        btnCleanRun.HasBorder = false;

        lvSysClean = new DarkTableGrid
        {
            Location = new Point(12, 66), Size = new Size(760, 260),
            HeaderHeight = 28, RowHeight = 28, FlexColIndex = 1,
            ShowCheckboxes = true, ShowSelectionAccent = false,
            Font = new Font(UiFont, 8.5f)
        };
        lvSysClean.Columns.Add(new DarkCol { Text = T("Categoría", "Category"), Width = 210, Align = HorizontalAlignment.Left });
        lvSysClean.Columns.Add(new DarkCol { Text = T("Ubicación / Alcance", "Location / Scope"), Width = 320, Align = HorizontalAlignment.Left });
        lvSysClean.Columns.Add(new DarkCol { Text = T("Tamaño", "Size"), Width = 105, Align = HorizontalAlignment.Right });
        lvSysClean.Columns.Add(new DarkCol { Text = T("Estado", "Status"), Width = 155, Align = HorizontalAlignment.Left });

        lvSysClean.IsRowChecked = delegate(int idx)
        {
            if (idx < 0 || idx >= lvSysClean.Items.Count) return false;
            var it = lvSysClean.Items[idx].Tag as CleanItemRow;
            return it != null && cleanCheckedSet.Contains(it.Id);
        };
        lvSysClean.RowMouseDown = delegate(int idx, MouseEventArgs me) { ToggleCleanRowAt(idx); };
        lvSysClean.SpacePressed = delegate { if (lvSysClean.FocusedIndex >= 0) ToggleCleanRowAt(lvSysClean.FocusedIndex); };

        btnCleanScan.Click    += delegate { EscanearLimpiezaDiscoAsync(); };
        btnCleanMarkAll.Click += delegate
        {
            bool allOn = true;
            foreach (var it in sysCleanRows) { if (!cleanCheckedSet.Contains(it.Id)) { allOn = false; break; } }
            foreach (var it in sysCleanRows) { if (allOn) cleanCheckedSet.Remove(it.Id); else cleanCheckedSet.Add(it.Id); }
            ActualizarResumenLimpieza();
            lvSysClean.Invalidate();
        };
        btnCleanRun.Click += delegate { EjecutarLimpiezaDiscoAsync(); };

        lblCleanTotal = new Label
        {
            Text = "", Font = new Font("Segoe UI Semibold", 8.5f), ForeColor = TextSoft, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 336), Size = new Size(760, 18)
        };
        pnlSysCleanCard.Controls.AddRange(new Control[]
        {
            lblCleanTitle, lblCleanSub, btnCleanScan, btnCleanMarkAll, btnCleanRun, lvSysClean, lblCleanTotal
        });
        pnlSysClean.Controls.Add(pnlSysCleanCard);

        // --- Sub-tab 2: Network & Startup ---
        pnlSysNet = new Panel { BackColor = Color.Transparent, Visible = false };
        pnlSysStartupCard = new RoundPanel { Radius = 12, FillColor = BgCard, BorderColor = BorderCol };
        var lblStTitle = new Label
        {
            Text = T("Gestor de Arranque", "Startup Manager"),
            Font = new Font(UiFont, 10.5f, FontStyle.Bold), ForeColor = TextMain, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 12), Size = new Size(240, 22), Tag = "sys_st_title"
        };
        lblStartupSub = new Label
        {
            Text = T("Pausa programas que se abren solos al encender sin borrarlos; reactívalos en 1 clic.",
                     "Pause auto-start programs safely without deleting them; re-enable anytime."),
            Font = new Font(UiFont, 8f), ForeColor = TextMuted, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 36), Size = new Size(400, 30)
        };
        btnStartupRefresh = MakePillBtn(T("Actualizar", "Refresh"), BtnSlate, IceBlue, 280, 12, 86, 26);
        btnStartupToggle  = MakePillBtn(T("Pausar / Activar", "Pause / Enable"), EmberDark, Color.White, 372, 12, 118, 26);
        btnStartupToggle.HasBorder = false;

        lvSysStartup = new DarkTableGrid
        {
            Location = new Point(12, 74), Size = new Size(460, 260),
            HeaderHeight = 28, RowHeight = 26, FlexColIndex = 0,
            ShowCheckboxes = false, ShowSelectionAccent = true,
            Font = new Font(UiFont, 8.5f)
        };
        lvSysStartup.Columns.Add(new DarkCol { Text = T("Programa", "Program"), Width = 220, Align = HorizontalAlignment.Left });
        lvSysStartup.Columns.Add(new DarkCol { Text = T("Origen", "Source"), Width = 108, Align = HorizontalAlignment.Left });
        lvSysStartup.Columns.Add(new DarkCol { Text = T("Estado", "Status"), Width = 102, Align = HorizontalAlignment.Left });
        lvSysStartup.IsRowSelected = delegate(int idx) { return idx >= 0 && idx < lvSysStartup.Items.Count && lvSysStartup.Items[idx].Selected; };
        lvSysStartup.RowMouseDown = delegate(int idx, MouseEventArgs me) { SeleccionarFilaUnica(lvSysStartup, idx); ActualizarBotonesArranque(); };
        btnStartupRefresh.Click += delegate { CargarArranque(); };
        btnStartupToggle.Click  += delegate { AlternarArranqueSeleccionado(); };

        pnlSysStartupCard.Controls.AddRange(new Control[]
        {
            lblStTitle, lblStartupSub, btnStartupRefresh, btnStartupToggle, lvSysStartup
        });

        pnlSysNetCard = new RoundPanel { Radius = 12, FillColor = BgCard, BorderColor = BorderCol };
        var lblNetTitle = new Label
        {
            Text = T("Red, DNS y Latencia para juegos", "Network, DNS & Gaming Latency"),
            Font = new Font(UiFont, 10.5f, FontStyle.Bold), ForeColor = TextMain, BackColor = Color.Transparent,
            AutoSize = true, Location = new Point(16, 12)
        };
        lblNetAdapter = new Label
        {
            Text = T("Adaptador: comprobando...", "Adapter: checking..."),
            Font = new Font("Segoe UI Semibold", 8.5f), ForeColor = IceBlue, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 40), Size = new Size(340, 18)
        };
        lblNetDns = new Label
        {
            Text = T("DNS actual: --", "Current DNS: --"),
            Font = new Font(UiFont, 8.25f), ForeColor = TextSoft, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 60), Size = new Size(340, 18)
        };
        btnDnsCf   = MakePillBtn("Cloudflare 1.1.1.1", Color.FromArgb(20, 62, 78), IceBlue, 16, 90, 164, 30);
        btnDnsGgl  = MakePillBtn("Google 8.8.8.8", BtnSlate, TextMain, 188, 90, 164, 30);
        btnDnsQ9   = MakePillBtn("Quad9 9.9.9.9", BtnSlate, TextMain, 16, 126, 164, 30);
        btnDnsAuto = MakePillBtn(T("Auto (DHCP)", "Auto (DHCP)"), BtnSlate, TextSoft, 188, 126, 164, 30);
        btnFlushDns = MakePillBtn(T("Vaciar caché DNS (Flush DNS)", "Flush DNS cache"), BtnSlate, Emerald, 16, 164, 336, 30);

        pnlNetSep = new Panel { BackColor = BorderCol, Height = 1, Location = new Point(16, 206), Size = new Size(336, 1) };
        lblTcpStatus = new Label
        {
            Text = T("Latencia TCP (Nagle / Throttling): comprobando...", "TCP Latency (Nagle / Throttling): checking..."),
            Font = new Font("Segoe UI Semibold", 8.5f), ForeColor = Amber, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 218), Size = new Size(340, 18)
        };
        lblTcpDesc = new Label
        {
            Text = T("Desactiva NetworkThrottlingIndex y activa TCPNoDelay / TcpAckFrequency en tu adaptador (pide Admin).",
                     "Disables NetworkThrottlingIndex and enables TCPNoDelay / TcpAckFrequency on interfaces (Admin)."),
            Font = new Font(UiFont, 8f), ForeColor = TextMuted, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 238), Size = new Size(340, 34)
        };
        btnTcpApply  = MakePillBtn(T("Aplicar TCP (Admin)", "Apply TCP (Admin)"), EmberDark, Color.White, 16, 280, 164, 30);
        btnTcpApply.HasBorder = false;
        btnTcpRevert = MakePillBtn(T("Restaurar TCP (Admin)", "Revert TCP (Admin)"), BtnSlate, TextSoft, 188, 280, 164, 30);

        btnDnsCf.Click   += delegate { CambiarDnsPreset("1.1.1.1|1.0.0.1"); };
        btnDnsGgl.Click  += delegate { CambiarDnsPreset("8.8.8.8|8.8.4.4"); };
        btnDnsQ9.Click   += delegate { CambiarDnsPreset("9.9.9.9|149.112.112.112"); };
        btnDnsAuto.Click += delegate { CambiarDnsPreset("auto"); };
        btnFlushDns.Click += delegate
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                int ec; string outTxt;
                RunToolSilent("ipconfig.exe", "/flushdns", out ec, out outTxt);
                BeginInvoke((Action)(() => SetBanner(T("✓ Caché DNS vaciada (ipconfig /flushdns).", "✓ DNS resolver cache flushed."), false)));
            });
        };
        btnTcpApply.Click  += delegate { EjecutarSysAccionConRefresco("tcp", "apply", true, delegate { ActualizarPanelRedAsync(); }); };
        btnTcpRevert.Click += delegate { EjecutarSysAccionConRefresco("tcp", "revert", true, delegate { ActualizarPanelRedAsync(); }); };

        pnlSysNetCard.Controls.AddRange(new Control[]
        {
            lblNetTitle, lblNetAdapter, lblNetDns, btnDnsCf, btnDnsGgl, btnDnsQ9, btnDnsAuto, btnFlushDns,
            pnlNetSep, lblTcpStatus, lblTcpDesc, btnTcpApply, btnTcpRevert
        });
        pnlSysNet.Controls.AddRange(new Control[] { pnlSysStartupCard, pnlSysNetCard });

        // --- Sub-tab 3: Privacy & Bloatware ---
        pnlSysPriv = new Panel { BackColor = Color.Transparent, Visible = false };
        pnlSysPrivCard = new RoundPanel { Radius = 12, FillColor = BgCard, BorderColor = BorderCol };
        var lblPrTitle = new Label
        {
            Text = T("Privacidad y Telemetría", "Privacy & Telemetry"),
            Font = new Font(UiFont, 10.25f, FontStyle.Bold), ForeColor = TextMain, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 12), Size = new Size(260, 22), Tag = "sys_pr_title"
        };
        lblPrivSub = new Label
        {
            Text = T("Quita Bing del Inicio, anuncios/trucos, Copilot, apps en 2º plano, P2P Updates o Telemetría.",
                     "Disable Start Bing Search, Windows tips/ads, Copilot, background UWP, Update P2P or Telemetry."),
            Font = new Font(UiFont, 8f), ForeColor = TextMuted, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 36), Size = new Size(400, 30)
        };
        btnPrivApply  = MakePillBtn(T("Aplicar", "Apply"), EmberDark, Color.White, 300, 12, 82, 26);
        btnPrivApply.HasBorder = false;
        btnPrivRevert = MakePillBtn(T("Revertir", "Revert"), BtnSlate, TextSoft, 388, 12, 82, 26);

        lvSysPriv = new DarkTableGrid
        {
            Location = new Point(12, 74), Size = new Size(460, 260),
            HeaderHeight = 28, RowHeight = 28, FlexColIndex = 0,
            ShowCheckboxes = false, ShowSelectionAccent = true,
            Font = new Font(UiFont, 8.5f)
        };
        lvSysPriv.Columns.Add(new DarkCol { Text = T("Ajuste", "Setting"), Width = 260, Align = HorizontalAlignment.Left });
        lvSysPriv.Columns.Add(new DarkCol { Text = T("Nivel", "Scope"), Width = 76, Align = HorizontalAlignment.Left });
        lvSysPriv.Columns.Add(new DarkCol { Text = T("Estado", "Status"), Width = 118, Align = HorizontalAlignment.Left });
        lvSysPriv.IsRowSelected = delegate(int idx) { return idx >= 0 && idx < lvSysPriv.Items.Count && lvSysPriv.Items[idx].Selected; };
        lvSysPriv.RowMouseDown  = delegate(int idx, MouseEventArgs me) { SeleccionarFilaUnica(lvSysPriv, idx); ActualizarBotonesPrivacidad(); };
        btnPrivApply.Click  += delegate { AplicarPrivacidadSeleccionada(false); };
        btnPrivRevert.Click += delegate { AplicarPrivacidadSeleccionada(true); };

        pnlSysPrivCard.Controls.AddRange(new Control[] { lblPrTitle, lblPrivSub, btnPrivApply, btnPrivRevert, lvSysPriv });

        pnlSysBloatCard = new RoundPanel { Radius = 12, FillColor = BgCard, BorderColor = BorderCol };
        var lblBlTitle = new Label
        {
            Text = T("Apps UWP", "UWP Apps"),
            Font = new Font(UiFont, 10.25f, FontStyle.Bold), ForeColor = TextMain, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 12), Size = new Size(140, 22), Tag = "sys_bl_title"
        };
        lblBloatSub = new Label
        {
            Text = T("Apps UWP opcionales de Microsoft. Microsoft Store, Xbox y drivers nunca se muestran.",
                     "Optional preinstalled Microsoft apps only. Store, Xbox and GPU drivers are never listed."),
            Font = new Font(UiFont, 8f), ForeColor = TextMuted, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 36), Size = new Size(400, 30)
        };
        btnBloatScan    = MakePillBtn(T("Buscar", "Scan"), BtnSlate, IceBlue, 180, 12, 74, 26);
        btnBloatMarkAll = MakePillBtn(T("Marcar todas", "Select all"), BtnSlate, TextSoft, 260, 12, 104, 26);
        btnBloatRemove  = MakePillBtn(T("Quitar", "Remove"), Color.FromArgb(145, 42, 46), Color.White, 370, 12, 96, 26);
        btnBloatRemove.HasBorder = false;

        lvSysBloat = new DarkTableGrid
        {
            Location = new Point(12, 74), Size = new Size(440, 260),
            HeaderHeight = 28, RowHeight = 26, FlexColIndex = 0,
            ShowCheckboxes = true, ShowSelectionAccent = false,
            Font = new Font(UiFont, 8.5f)
        };
        lvSysBloat.Columns.Add(new DarkCol { Text = T("Aplicación preinstalada", "Preinstalled App"), Width = 300, Align = HorizontalAlignment.Left });
        lvSysBloat.Columns.Add(new DarkCol { Text = T("Estado", "Status"), Width = 112, Align = HorizontalAlignment.Left });
        lvSysBloat.IsRowChecked = delegate(int idx)
        {
            if (idx < 0 || idx >= lvSysBloat.Items.Count) return false;
            var it = lvSysBloat.Items[idx].Tag as BloatItemRow;
            return it != null && bloatCheckedSet.Contains(it.Package);
        };
        lvSysBloat.RowMouseDown = delegate(int idx, MouseEventArgs me) { ToggleBloatRowAt(idx); };
        lvSysBloat.SpacePressed = delegate { if (lvSysBloat.FocusedIndex >= 0) ToggleBloatRowAt(lvSysBloat.FocusedIndex); };
        btnBloatScan.Click    += delegate { EscanearBloatwareAsync(); };
        btnBloatMarkAll.Click += delegate
        {
            bool allOn = sysBloatRows.Count > 0;
            foreach (var it in sysBloatRows) { if (!bloatCheckedSet.Contains(it.Package)) { allOn = false; break; } }
            foreach (var it in sysBloatRows) { if (allOn) bloatCheckedSet.Remove(it.Package); else bloatCheckedSet.Add(it.Package); }
            ActualizarBotonesBloat();
            ActualizarTextosEstado();
            lvSysBloat.Invalidate();
        };
        btnBloatRemove.Click += delegate { ConfirmarDesinstalarBloatware(); };

        pnlSysBloatCard.Controls.AddRange(new Control[] { lblBlTitle, lblBloatSub, btnBloatScan, btnBloatMarkAll, btnBloatRemove, lvSysBloat });
        pnlSysPriv.Controls.AddRange(new Control[] { pnlSysPrivCard, pnlSysBloatCard });

        // --- Sub-tab 1: Windows VRAM Reserve (Dynamic per-GPU) ---
        pnlSysVram = new Panel { BackColor = Color.Transparent, Visible = false };
        pnlSysVramInfo = new RoundPanel { Radius = 12, FillColor = BgCard, BorderColor = BorderCol };
        var lblVramInfoTitle = new Label
        {
            Text = T("Tu GPU y Presupuesto DXGI en vivo", "Your GPU & Live DXGI Budget"),
            Font = new Font(UiFont, 10.5f, FontStyle.Bold), ForeColor = TextMain, BackColor = Color.Transparent,
            AutoSize = true, UseMnemonic = false, Location = new Point(16, 14)
        };
        btnVramRefresh = MakePillBtn("", BtnSlate, IceBlue, 420, 12, 30, 26);
        btnVramRefresh.VectorGlyph = "refresh";
        btnVramRefresh.Click += delegate { ActualizarPanelReservaVram(); };

        lblVramGpuHead = new Label
        {
            Text = T("Detectando GPU...", "Detecting GPU..."),
            Font = new Font("Segoe UI Semibold", 9.25f), ForeColor = Amber, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 44), Size = new Size(440, 20)
        };
        pnlDxgiLiveBar = new Panel { BackColor = BgCard, Location = new Point(16, 70), Size = new Size(440, 11) };
        pnlDxgiLiveBar.Paint += new PaintEventHandler(PaintDxgiLiveMeter);

        lblVramDxgiText = new Label
        {
            Text = T("DXGI en vivo: comprobando...", "Live DXGI budget: checking..."),
            Font = new Font("Segoe UI Semibold", 8.75f), ForeColor = Emerald, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 88), Size = new Size(440, 18)
        };
        lblVramDxgiSub = new Label
        {
            Text = "",
            Font = new Font("Segoe UI", 8f), ForeColor = TextSoft, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 108), Size = new Size(440, 16)
        };
        lblVramRegText = new Label
        {
            Text = "",
            Font = new Font("Segoe UI Semibold", 8.5f), ForeColor = IceBlue, BackColor = Color.Transparent,
            AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Location = new Point(16, 130), Size = new Size(440, 18)
        };
        pnlSysVramSep = new Panel { BackColor = BorderCol, Height = 1, Location = new Point(16, 156), Size = new Size(440, 1) };
        lblVramImpactNote = new Label
        {
            Text = "",
            Font = new Font("Segoe UI", 8.3f), ForeColor = TextSoft, BackColor = Color.Transparent,
            AutoSize = false, UseMnemonic = false, Location = new Point(16, 166), Size = new Size(440, 175)
        };
        pnlSysVramInfo.Controls.AddRange(new Control[]
        {
            lblVramInfoTitle, btnVramRefresh, lblVramGpuHead, pnlDxgiLiveBar,
            lblVramDxgiText, lblVramDxgiSub, lblVramRegText, pnlSysVramSep, lblVramImpactNote
        });

        pnlSysVramActions = new RoundPanel { Radius = 12, FillColor = BgCard, BorderColor = BorderCol };
        var lblVramActTitle = new Label
        {
            Text = T("Ajuste dinámico de reserva (100% reversible)", "Dynamic Reserve Tune (100% Reversible)"),
            Font = new Font(UiFont, 10.5f, FontStyle.Bold), ForeColor = TextMain, BackColor = Color.Transparent,
            AutoSize = true, Location = new Point(16, 14)
        };
        lblVramActSub = new Label
        {
            Text = T("0% CPU / 0 MB RAM en segundo plano · Aplica tras reiniciar Windows.",
                     "0% CPU / 0 MB RAM background cost · Applies after Windows reboot."),
            Font = new Font("Segoe UI", 8f), ForeColor = TextMuted, BackColor = Color.Transparent,
            AutoSize = false, UseMnemonic = false, Location = new Point(16, 38), Size = new Size(400, 32)
        };
        btnVramLvl1  = MakePillBtn("", Color.FromArgb(22, 46, 58), IceBlue, 16, 78, 380, 42);
        btnVramLvl2  = MakePillBtn("", Color.FromArgb(20, 56, 42), Emerald, 16, 128, 380, 42);
        btnVramLvl3  = MakePillBtn("", EmberGlow, EmberHover, 16, 178, 380, 42);
        btnVramReset = MakePillBtn(T("Restaurar reserva de fábrica (10% / 5% · Admin)", "Restore Windows defaults (10% / 5% · Admin)"), BtnSlate, TextMain, 16, 232, 380, 36);
        btnVramLvl1.BorderColor  = Color.FromArgb(36, 94, 122);
        btnVramLvl2.BorderColor  = Color.FromArgb(36, 120, 82);
        btnVramLvl3.BorderColor  = Color.FromArgb(148, 68, 28);

        lblVramActionNote = new Label
        {
            Text = "",
            Font = new Font("Segoe UI", 8.2f), ForeColor = Amber, BackColor = Color.Transparent,
            AutoSize = false, UseMnemonic = false, Location = new Point(16, 278), Size = new Size(380, 60)
        };
        btnVramLvl1.Click  += delegate { AplicarNivelReservaVram(1); };
        btnVramLvl2.Click  += delegate { AplicarNivelReservaVram(2); };
        btnVramLvl3.Click  += delegate { AplicarNivelReservaVram(3); };
        btnVramReset.Click += delegate { RestaurarReservaVram(); };

        pnlSysVramActions.Controls.AddRange(new Control[]
        {
            lblVramActTitle, lblVramActSub, btnVramLvl1, btnVramLvl2, btnVramLvl3, btnVramReset, lblVramActionNote
        });
        pnlSysVram.Controls.AddRange(new Control[] { pnlSysVramInfo, pnlSysVramActions });

        pnlViewSys.Controls.AddRange(new Control[] { pnlSysHeader, pnlSysPerf, pnlSysVram, pnlSysClean, pnlSysNet, pnlSysPriv });
    }

    void ColocarVistaSistema(int innerW, int viewH)
    {
        if (pnlSysHeader == null) return;
        pnlSysHeader.SetBounds(0, 0, innerW, 82);
        subSysPerf.Location  = new Point(14, 10);
        subSysVram.Location  = new Point(subSysPerf.Right + 4, 10);
        subSysClean.Location = new Point(subSysVram.Right + 4, 10);
        subSysNet.Location   = new Point(subSysClean.Right + 4, 10);
        subSysPriv.Location  = new Point(subSysNet.Right + 4, 10);
        lblSysHeaderHint.Location = new Point(Math.Max(subSysPriv.Right + 8, innerW - lblSysHeaderHint.Width - 16), 15);
        lblSysSummary.SetBounds(16, 48, innerW - 32, 20);

        int subH = Math.Max(220, viewH - 92);
        pnlSysPerf.SetBounds(0, 92, innerW, subH);
        pnlSysVram.SetBounds(0, 92, innerW, subH);
        pnlSysClean.SetBounds(0, 92, innerW, subH);
        pnlSysNet.SetBounds(0, 92, innerW, subH);
        pnlSysPriv.SetBounds(0, 92, innerW, subH);

        // Sub 0: Performance & Power
        int pLeftW  = (int)(innerW * 0.58);
        int pRightW = innerW - pLeftW - 14;
        pnlSysPerfLive.SetBounds(0, 0, pLeftW, subH);
        foreach (Control c in pnlSysPerfLive.Controls)
        {
            if (object.Equals(c.Tag, "sys_live_sw")) c.Location = new Point(pLeftW - 56, c.Top);
            else if (object.Equals(c.Tag, "sys_live_sub")) c.Width = Math.Max(180, pLeftW - 178);
            else if (object.Equals(c.Tag, "sys_live_sep")) c.Width = pLeftW - 32;
        }
        btnSysRamPct.Location = new Point(chkSysAutoRam.Left - btnSysRamPct.Width - 10, chkSysAutoRam.Top - 1);
        lblSysLiveState.SetBounds(16, subH - 28, pLeftW - 32, 18);

        pnlSysPower.SetBounds(pLeftW + 14, 0, pRightW, subH);
        lblPowerPlanCur.Width = pRightW - 32;
        btnPowerHigh.Width    = pRightW - 32;
        btnPowerBal.Width     = pRightW - 32;
        btnPowerUlt.Width     = pRightW - 32;
        pnlSysPowerSep.Width  = pRightW - 32;
        lblHiberCur.Width     = pRightW - 32;
        btnHiberOff.Width     = pRightW - 32;
        btnHiberOn.Width      = pRightW - 32;

        // Sub 1: Windows VRAM Reserve
        int vLeftW  = (int)(innerW * 0.52);
        int vRightW = innerW - vLeftW - 14;
        pnlSysVramInfo.SetBounds(0, 0, vLeftW, subH);
        btnVramRefresh.Location = new Point(vLeftW - 44, 12);
        lblVramGpuHead.Width    = vLeftW - 32;
        pnlDxgiLiveBar.Width    = vLeftW - 32;
        lblVramDxgiText.Width   = vLeftW - 32;
        lblVramDxgiSub.Width    = vLeftW - 32;
        lblVramRegText.Width    = vLeftW - 32;
        pnlSysVramSep.Width     = vLeftW - 32;
        lblVramImpactNote.SetBounds(16, 166, vLeftW - 32, Math.Max(100, subH - 180));

        pnlSysVramActions.SetBounds(vLeftW + 14, 0, vRightW, subH);
        lblVramActSub.Width = vRightW - 32;
        btnVramLvl1.Width   = vRightW - 32;
        btnVramLvl2.Width   = vRightW - 32;
        btnVramLvl3.Width   = vRightW - 32;
        btnVramReset.Width  = vRightW - 32;
        lblVramActionNote.SetBounds(16, 278, vRightW - 32, Math.Max(40, subH - 292));

        // Sub 1: Cleaner
        pnlSysCleanCard.SetBounds(0, 0, innerW, subH);
        btnCleanRun.SetBounds(innerW - 154, 14, 138, 30);
        btnCleanMarkAll.SetBounds(btnCleanRun.Left - 128, 14, 122, 30);
        btnCleanScan.SetBounds(btnCleanMarkAll.Left - 124, 14, 118, 30);
        foreach (Control cc in pnlSysCleanCard.Controls) { if (object.Equals(cc.Tag, "sys_clean_title")) cc.Width = Math.Max(180, btnCleanScan.Left - 24); }
        lblCleanSub.Width        = Math.Max(200, btnCleanScan.Left - 24);
        lvSysClean.SetBounds(12, 66, innerW - 24, Math.Max(120, subH - 104));
        if (lvSysClean.Columns.Count >= 4)
        {
            lvSysClean.Columns[0].Width = 220;
            lvSysClean.Columns[2].Width = 105;
            lvSysClean.Columns[3].Width = 155;
            lvSysClean.UpdateFlexColumnWidth();
        }
        lblCleanTotal.SetBounds(16, subH - 28, innerW - 32, 18);

        // Sub 2: Network & Startup
        int nLeftW  = (int)(innerW * 0.53);
        int nRightW = innerW - nLeftW - 14;
        pnlSysStartupCard.SetBounds(0, 0, nLeftW, subH);
        btnStartupToggle.Location  = new Point(nLeftW - 134, 12);
        btnStartupRefresh.Location = new Point(btnStartupToggle.Left - 92, 12);
        foreach (Control sc in pnlSysStartupCard.Controls) { if (object.Equals(sc.Tag, "sys_st_title")) sc.Width = Math.Max(140, btnStartupRefresh.Left - 24); }
        lblStartupSub.Width        = nLeftW - 32;
        lvSysStartup.SetBounds(12, 74, nLeftW - 24, Math.Max(120, subH - 88));
        if (lvSysStartup.Columns.Count >= 3)
        {
            lvSysStartup.Columns[1].Width = 108;
            lvSysStartup.Columns[2].Width = 102;
            lvSysStartup.UpdateFlexColumnWidth();
        }

        pnlSysNetCard.SetBounds(nLeftW + 14, 0, nRightW, subH);
        lblNetAdapter.Width = nRightW - 32;
        lblNetDns.Width     = nRightW - 32;
        int halfNetW = (nRightW - 40) / 2;
        btnDnsCf.SetBounds(16, 90, halfNetW, 30);
        btnDnsGgl.SetBounds(24 + halfNetW, 90, halfNetW, 30);
        btnDnsQ9.SetBounds(16, 126, halfNetW, 30);
        btnDnsAuto.SetBounds(24 + halfNetW, 126, halfNetW, 30);
        btnFlushDns.SetBounds(16, 164, nRightW - 32, 30);
        pnlNetSep.SetBounds(16, 206, nRightW - 32, 1);
        lblTcpStatus.Width = nRightW - 32;
        lblTcpDesc.Width   = nRightW - 32;
        btnTcpApply.SetBounds(16, 280, halfNetW, 30);
        btnTcpRevert.SetBounds(24 + halfNetW, 280, halfNetW, 30);

        // Sub 3: Privacy & Bloatware
        int prLeftW  = (int)(innerW * 0.52);
        int prRightW = innerW - prLeftW - 14;
        pnlSysPrivCard.SetBounds(0, 0, prLeftW, subH);
        btnPrivRevert.Location = new Point(prLeftW - 98, 12);
        btnPrivApply.Location  = new Point(btnPrivRevert.Left - 88, 12);
        foreach (Control pc in pnlSysPrivCard.Controls) { if (object.Equals(pc.Tag, "sys_pr_title")) pc.Width = Math.Max(140, btnPrivApply.Left - 24); }
        lblPrivSub.Width       = prLeftW - 32;
        lvSysPriv.SetBounds(12, 74, prLeftW - 24, Math.Max(120, subH - 88));
        if (lvSysPriv.Columns.Count >= 3)
        {
            lvSysPriv.Columns[1].Width = 76;
            lvSysPriv.Columns[2].Width = 118;
            lvSysPriv.UpdateFlexColumnWidth();
        }

        pnlSysBloatCard.SetBounds(prLeftW + 14, 0, prRightW, subH);
        btnBloatRemove.SetBounds(prRightW - 114, 12, 98, 26);
        btnBloatMarkAll.SetBounds(btnBloatRemove.Left - 116, 12, 110, 26);
        btnBloatScan.SetBounds(btnBloatMarkAll.Left - 80, 12, 74, 26);
        foreach (Control bc in pnlSysBloatCard.Controls) { if (object.Equals(bc.Tag, "sys_bl_title")) bc.Width = Math.Max(70, btnBloatScan.Left - 22); }
        lblBloatSub.Width       = prRightW - 32;
        lvSysBloat.SetBounds(12, 74, prRightW - 24, Math.Max(120, subH - 88));
        if (lvSysBloat.Columns.Count >= 2)
        {
            lvSysBloat.Columns[1].Width = 112;
            lvSysBloat.UpdateFlexColumnWidth();
        }
    }

    void SwitchSysSubTab(int sub)
    {
        bool changed = (sysSubTab != sub);
        sysSubTab = sub;
        RoundBtn[] subs = { subSysPerf, subSysVram, subSysClean, subSysNet, subSysPriv };
        Panel[] pans = { pnlSysPerf, pnlSysVram, pnlSysClean, pnlSysNet, pnlSysPriv };
        for (int i = 0; i < subs.Length; i++)
        {
            bool sel = (i == sub);
            subs[i].FgColor = sel ? TextMain : TextMuted;
            subs[i].UnderlineActive = sel;
            subs[i].Invalidate();
            pans[i].Visible = sel;
        }
        if (sub == 0) { ActualizarEstadoLiveSistema(); ActualizarPanelEnergiaAsync(); }
        else if (sub == 1) ActualizarPanelReservaVram();
        else if (sub == 2 && sysCleanRows.Count == 0) EscanearLimpiezaDiscoAsync();
        else if (sub == 3) { CargarArranque(); ActualizarPanelRedAsync(); }
        else if (sub == 4) { CargarPrivacidad(); if (sysBloatRows.Count == 0) EscanearBloatwareAsync(); else { ActualizarBotonesBloat(); ActualizarBotonesPrivacidad(); } }

        ActualizarTextosEstado();
        if (changed) IniciarMicroAnimacion(pans[sub], 0, 92, 6);
    }

    void ActualizarVistaSistema()
    {
        if (!sysInitialized)
        {
            sysInitialized = true;
            SwitchSysSubTab(sysSubTab);
            return;
        }
        if (sysSubTab == 0) { ActualizarEstadoLiveSistema(); ActualizarPanelEnergiaAsync(); }
        else if (sysSubTab == 1) ActualizarPanelReservaVram();
        else if (sysSubTab == 2) ActualizarResumenLimpieza();
        else if (sysSubTab == 3) { CargarArranque(); ActualizarPanelRedAsync(); }
        else if (sysSubTab == 4) { CargarPrivacidad(); ActualizarBotonesBloat(); }
    }

    void SeleccionarFilaUnica(DarkTableGrid grid, int idx)
    {
        if (idx < 0 || idx >= grid.Items.Count) return;
        for (int i = 0; i < grid.Items.Count; i++) grid.Items[i].Selected = (i == idx);
        grid.FocusedIndex = idx;
        grid.Invalidate();
    }

    void ProcesarOptimizadoresEnVivo()
    {
        try
        {
            if (chkSysEcoQos != null && chkSysEcoQos.Checked) AplicacionEcoQosEnTick();

            bool autoRam = chkSysAutoRam != null && chkSysAutoRam.Checked;
            bool standby = chkSysStandbyGuard != null && chkSysStandbyGuard.Checked;
            if (autoRam || standby)
            {
                var ms = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)) };
                if (GlobalMemoryStatusEx(ref ms))
                {
                    DateTime now = DateTime.UtcNow;
                    bool fireAuto = autoRam && ms.dwMemoryLoad >= autoRamThresholdPct && (now - lastAutoRamUtc).TotalSeconds >= 90;
                    bool fireStandby = standby && ms.ullAvailPhys < 1024UL * 1048576UL && (now - lastAutoStandbyUtc).TotalSeconds >= 60;
                    if (fireAuto || fireStandby)
                    {
                        if (fireAuto) lastAutoRamUtc = now;
                        if (fireStandby) lastAutoStandbyUtc = now;
                        var skipPids = ObtenerPidsProtegidosParaRam();
                        bool hasGame = protectedVramMb >= 500;
                        bool deep = IsRunningAsAdmin();
                        ThreadPool.QueueUserWorkItem(delegate
                        {
                            try
                            {
                                string resLine = RunMemReductWorker(deep, skipPids, hasGame);
                                if (!IsDisposed && IsHandleCreated)
                                {
                                    BeginInvoke((Action)(() =>
                                    {
                                        MostrarResultadoLimpiezaRam(resLine, false);
                                        ActualizarEstadoLiveSistema();
                                    }));
                                }
                            }
                            catch { }
                        });
                    }
                }
            }
            if (activeTab == 2 && sysSubTab == 0) ActualizarEstadoLiveSistema();
        }
        catch { }
    }

    void ActualizarEstadoLiveSistema()
    {
        if (lblSysLiveState == null) return;
        string timerStr = timerResActive ? "0.5 ms (ON)" : T("Windows normal", "Windows default");
        string ecoStr = (chkSysEcoQos != null && chkSysEcoQos.Checked)
            ? string.Format(T("activo ({0} proc.)", "active ({0} proc.)"), ecoQosPids.Count)
            : T("inactivo", "off");
        uint memPct = 0;
        try
        {
            var ms = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)) };
            if (GlobalMemoryStatusEx(ref ms)) memPct = ms.dwMemoryLoad;
        }
        catch { }
        lblSysLiveState.Text = string.Format("Timer: {0}  ·  EcoQoS: {1}  ·  RAM: {2}%", timerStr, ecoStr, memPct);
    }

    void AplicarTimerResolucion()
    {
        try
        {
            uint minR, maxR, curR;
            if (NtQueryTimerResolution(out minR, out maxR, out curR) == 0)
            {
                uint target = Math.Max(5000u, maxR);
                if (NtSetTimerResolution(target, true, out curR) == 0)
                {
                    timerResActive = true;
                    SetBanner(T("✓ Temporizador de Windows fijado a ~0.5 ms (baja latencia).", "✓ Windows timer resolution set to ~0.5 ms."), false);
                    return;
                }
            }
        }
        catch { }
        SetBanner(T("No se pudo cambiar la resolución del temporizador.", "Could not change timer resolution."), false);
    }

    void RestaurarTimerResolucion()
    {
        if (!timerResActive) return;
        try { uint curR; NtSetTimerResolution(0, false, out curR); } catch { }
        timerResActive = false;
    }

    bool SetEcoQosPid(int pid, bool enable)
    {
        IntPtr h = OpenProcess(0x0200 | 0x1000, false, pid);
        if (h == IntPtr.Zero) return false;
        try
        {
            var state = new PROCESS_POWER_THROTTLING_STATE
            {
                Version = 1,
                ControlMask = 1,
                StateMask = enable ? 1u : 0u
            };
            return SetProcessInformation(h, 4, ref state, Marshal.SizeOf(typeof(PROCESS_POWER_THROTTLING_STATE)));
        }
        catch { return false; }
        finally { CloseHandle(h); }
    }

    void AplicarEcoQosEnSegundoPlano() { AplicacionEcoQosEnTick(); }

    void AplicacionEcoQosEnTick()
    {
        int fgPid = lastExternalFgPid;
        if (fgPid > 0 && ecoQosPids.Contains(fgPid))
        {
            SetEcoQosPid(fgPid, false);
            ecoQosPids.Remove(fgPid);
        }
        var skip = ObtenerPidsProtegidosParaRam();
        int selfPid = Process.GetCurrentProcess().Id;
        int mySession = Process.GetCurrentProcess().SessionId;
        foreach (var p in Process.GetProcesses())
        {
            try
            {
                if (p.SessionId != mySession || p.Id == selfPid || p.Id == fgPid || skip.Contains(p.Id)) continue;
                string name = p.ProcessName;
                if (WinSystemNames.Contains(name) || Protegidos.Contains(name)) continue;
                if (!BrowsersList.Contains(name) && !CefClientsList.Contains(name) && !RecomendadosCerrar.Contains(name)) continue;
                if (!ecoQosPids.Contains(p.Id) && SetEcoQosPid(p.Id, true))
                    ecoQosPids.Add(p.Id);
            }
            catch { }
            finally { p.Dispose(); }
        }
        lastEcoForegroundPid = fgPid;
    }

    void RestaurarEcoQosTodos()
    {
        foreach (int pid in ecoQosPids)
        {
            try { SetEcoQosPid(pid, false); } catch { }
        }
        ecoQosPids.Clear();
    }

    void ActualizarPanelEnergiaAsync()
    {
        ThreadPool.QueueUserWorkItem(delegate
        {
            int ec; string pOut;
            RunToolSilent("powercfg.exe", "/getactivescheme", out ec, out pOut);
            string planLabel = T("Desconocido", "Unknown");
            string planKind = "";
            if (!string.IsNullOrEmpty(pOut))
            {
                if (pOut.IndexOf("8c5e7fda", StringComparison.OrdinalIgnoreCase) >= 0) planKind = "high";
                else if (pOut.IndexOf("381b4222", StringComparison.OrdinalIgnoreCase) >= 0) planKind = "bal";
                else if (pOut.IndexOf("e9a42b02", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         pOut.IndexOf("Máximo rendimiento", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         pOut.IndexOf("Ultimate", StringComparison.OrdinalIgnoreCase) >= 0) planKind = "ult";

                int par = pOut.IndexOf('(');
                int end = pOut.LastIndexOf(')');
                if (par >= 0 && end > par) planLabel = pOut.Substring(par + 1, end - par - 1).Trim();
                else planLabel = pOut.Trim();
            }
            string sysDrive = Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\";
            string hiberPath = Path.Combine(sysDrive, "hiberfil.sys");
            bool hiberOn = false;
            string hiberGbTxt = "";
            string hiberStr = T("Hibernación: desactivada (0 GB)", "Hibernation: disabled (0 GB)");
            try
            {
                if (File.Exists(hiberPath))
                {
                    hiberOn = true;
                    var fi = new FileInfo(hiberPath);
                    double gb = fi.Length / (1024.0 * 1024.0 * 1024.0);
                    hiberGbTxt = string.Format("{0:0.0} GB", gb);
                    hiberStr = string.Format(T("Hibernación: activa ({0:0.0} GB en {1})", "Hibernation: active ({0:0.0} GB on {1})"), gb, sysDrive);
                }
            }
            catch
            {
                hiberOn = true;
                hiberStr = T("Hibernación: archivo presente en disco", "Hibernation: active on system drive");
            }
            try
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke((Action)(() =>
                    {
                        if (lblPowerPlanCur != null) lblPowerPlanCur.Text = T("Plan actual: ", "Active plan: ") + planLabel;
                        if (lblHiberCur != null) lblHiberCur.Text = hiberStr;
                        if (btnPowerHigh != null)
                        {
                            bool isHigh = planKind == "high";
                            btnPowerHigh.Text = isHigh ? T("✓ Alto rendimiento (activo)", "✓ High Performance (active)") : T("Alto rendimiento", "High Performance");
                            btnPowerHigh.Enabled = !isHigh;
                        }
                        if (btnPowerBal != null)
                        {
                            bool isBal = planKind == "bal";
                            btnPowerBal.Text = isBal ? T("✓ Equilibrado (activo)", "✓ Balanced (active)") : T("Equilibrado (por defecto)", "Balanced (Default)");
                            btnPowerBal.Enabled = !isBal;
                        }
                        if (btnPowerUlt != null)
                        {
                            bool isUlt = planKind == "ult";
                            btnPowerUlt.Text = isUlt ? T("✓ Máximo rendimiento (activo)", "✓ Ultimate Performance (active)") : T("Máximo rendimiento (Admin)", "Ultimate Performance (Admin)");
                            btnPowerUlt.Enabled = !isUlt;
                        }
                        if (btnHiberOff != null && btnHiberOn != null)
                        {
                            btnHiberOff.Text = hiberOn
                                ? (string.IsNullOrEmpty(hiberGbTxt) ? T("Desactivar hibernación (Admin)", "Disable hibernation (Admin)") : string.Format(T("Desactivar hibernación · libera {0}", "Disable hibernation · free {0}"), hiberGbTxt))
                                : T("✓ Hibernación desactivada", "✓ Hibernation disabled");
                            btnHiberOff.Enabled = hiberOn;
                            btnHiberOn.Text = hiberOn ? T("✓ Hibernación activa", "✓ Hibernation active") : T("Reactivar hibernación (Admin)", "Re-enable hibernation (Admin)");
                            btnHiberOn.Enabled = !hiberOn;
                        }
                    }));
                }
            }
            catch { }
        });
    }

    // --- Cleaner helpers (BleachBit style, native C#) ---
    static long SumarTamanoDir(string dir, string pattern)
    {
        long total = 0;
        if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return 0;
        try
        {
            var di = new DirectoryInfo(dir);
            foreach (var fi in di.GetFiles(pattern ?? "*", SearchOption.AllDirectories))
                total += fi.Length;
        }
        catch
        {
            try
            {
                foreach (string f in Directory.GetFiles(dir, pattern ?? "*"))
                    try { total += new FileInfo(f).Length; } catch { }
                foreach (string d in Directory.GetDirectories(dir))
                    total += SumarTamanoDir(d, pattern);
            }
            catch { }
        }
        return total;
    }

    static string FormatearBytes(long bytes)
    {
        if (bytes <= 0) return "0 MB";
        if (bytes >= 1073741824L) return string.Format("{0:0.00} GB", bytes / 1073741824.0);
        return string.Format("{0:0.0} MB", bytes / 1048576.0);
    }

    void ToggleCleanRowAt(int idx)
    {
        if (idx < 0 || idx >= lvSysClean.Items.Count) return;
        var it = lvSysClean.Items[idx].Tag as CleanItemRow;
        if (it == null) return;
        if (cleanCheckedSet.Contains(it.Id)) cleanCheckedSet.Remove(it.Id);
        else cleanCheckedSet.Add(it.Id);
        lvSysClean.FocusedIndex = idx;
        ActualizarResumenLimpieza();
        lvSysClean.Invalidate();
    }

    void ActualizarResumenLimpieza()
    {
        if (lblCleanTotal == null) return;
        long selBytes = 0;
        int selCnt = 0;
        bool allOn = sysCleanRows.Count > 0;
        foreach (var it in sysCleanRows)
        {
            if (cleanCheckedSet.Contains(it.Id)) { selCnt++; selBytes += it.SizeBytes; }
            else allOn = false;
        }
        lblCleanTotal.Text = string.Format(
            T("Marcadas {0} categorías · Espacio estimado a liberar: {1}", "Selected {0} categories · Estimated space to free: {1}"),
            selCnt, FormatearBytes(selBytes));
        if (btnCleanMarkAll != null)
        {
            btnCleanMarkAll.Text = allOn ? T("Desmarcar todas", "Unselect all") : T("Marcar todas", "Select all");
            btnCleanMarkAll.Enabled = sysCleanRows.Count > 0 && !cleanScanning;
        }
        if (btnCleanRun != null)
        {
            btnCleanRun.Text = selCnt > 0 ? string.Format(T("Limpiar ({0})", "Clean ({0})"), selCnt) : T("Nada marcado", "None selected");
            btnCleanRun.Enabled = selCnt > 0;
        }
        ActualizarTextosEstado();
    }

    void EscanearLimpiezaDiscoAsync()
    {
        if (cleanScanning) return;
        cleanScanning = true;
        if (btnCleanScan != null) btnCleanScan.Enabled = false;
        if (lblCleanTotal != null) lblCleanTotal.Text = T("Calculando tamaño de temporales y cachés de GPU...", "Scanning temp files and GPU shader caches...");

        string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string localLow = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "LocalLow");
        string userTemp = Path.GetTempPath();
        string winTemp = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");

        ThreadPool.QueueUserWorkItem(delegate
        {
            var list = new List<CleanItemRow>();

            long sUserTemp = SumarTamanoDir(userTemp, null);
            list.Add(new CleanItemRow { Id = "win_user_temp", Name = T("Temporales de usuario (%TEMP%)", "User Temp (%TEMP%)"), Detail = userTemp, SizeBytes = sUserTemp, SizeText = FormatearBytes(sUserTemp), StatusText = sUserTemp > 0 ? T("Listo", "Ready") : T("Limpio", "Clean") });

            string dxDir = Path.Combine(localApp, "D3DSCache");
            long sDx = SumarTamanoDir(dxDir, null);
            list.Add(new CleanItemRow { Id = "dx_cache", Name = T("Caché DirectX Shader (D3DSCache)", "DirectX Shader Cache"), Detail = dxDir, SizeBytes = sDx, SizeText = FormatearBytes(sDx), StatusText = sDx > 0 ? T("Listo", "Ready") : T("Limpio", "Clean") });

            long sNv = SumarTamanoDir(Path.Combine(localLow, @"NVIDIA\PerDriverVersion\DXCache"), null)
                     + SumarTamanoDir(Path.Combine(localApp, @"NVIDIA\DXCache"), null)
                     + SumarTamanoDir(Path.Combine(localApp, @"NVIDIA\GLCache"), null);
            list.Add(new CleanItemRow { Id = "nv_cache", Name = T("Caché shaders NVIDIA (DX / GLCache)", "NVIDIA Shader Cache (DX/GL)"), Detail = "NVIDIA\\DXCache + GLCache", SizeBytes = sNv, SizeText = FormatearBytes(sNv), StatusText = sNv > 0 ? T("Listo", "Ready") : T("Limpio", "Clean") });

            long sAmd = SumarTamanoDir(Path.Combine(localApp, @"AMD\DxCache"), null)
                      + SumarTamanoDir(Path.Combine(localLow, @"AMD\DxCache"), null)
                      + SumarTamanoDir(Path.Combine(localApp, @"AMD\GLCache"), null);
            list.Add(new CleanItemRow { Id = "amd_cache", Name = T("Caché shaders AMD (Dx / GLCache)", "AMD Shader Cache (Dx/GL)"), Detail = "AMD\\DxCache + GLCache", SizeBytes = sAmd, SizeText = FormatearBytes(sAmd), StatusText = sAmd > 0 ? T("Listo", "Ready") : T("Limpio", "Clean") });

            string expDir = Path.Combine(localApp, @"Microsoft\Windows\Explorer");
            long sTh = SumarTamanoDir(expDir, "thumbcache_*.db");
            list.Add(new CleanItemRow { Id = "thumbs", Name = T("Caché de miniaturas de Windows", "Windows Thumbnail Cache"), Detail = "Explorer\\thumbcache_*.db", SizeBytes = sTh, SizeText = FormatearBytes(sTh), StatusText = sTh > 0 ? T("Listo", "Ready") : T("Limpio", "Clean") });

            long sRec = 0;
            try
            {
                var rbi = new SHQUERYRBINFO { cbSize = Marshal.SizeOf(typeof(SHQUERYRBINFO)) };
                if (SHQueryRecycleBinW(null, ref rbi) == 0) sRec = rbi.i64Size;
            }
            catch { }
            list.Add(new CleanItemRow { Id = "recycle", Name = T("Papelera de reciclaje", "Windows Recycle Bin"), Detail = T("Todos los archivos en Papelera", "All files in Recycle Bin"), SizeBytes = sRec, SizeText = FormatearBytes(sRec), StatusText = sRec > 0 ? T("Listo", "Ready") : T("Vacía", "Empty") });

            long sWinTemp = SumarTamanoDir(winTemp, null);
            list.Add(new CleanItemRow { Id = "win_sys_temp", Name = T("Temporales Windows (C:\\Windows\\Temp)", "Windows System Temp"), Detail = winTemp + " (Admin)", SizeBytes = sWinTemp, SizeText = FormatearBytes(sWinTemp), StatusText = T("Pide Admin al limpiar", "Admin on clean"), NeedsAdmin = true });

            try
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke((Action)(() =>
                    {
                        cleanScanning = false;
                        if (btnCleanScan != null) btnCleanScan.Enabled = true;
                        sysCleanRows.Clear();
                        sysCleanRows.AddRange(list);
                        ReconstruirTablaLimpieza();
                    }));
                }
            }
            catch { cleanScanning = false; }
        });
    }

    void ReconstruirTablaLimpieza()
    {
        if (lvSysClean == null) return;
        lvSysClean.BeginUpdate();
        lvSysClean.Items.Clear();
        foreach (var it in sysCleanRows)
        {
            var dr = new DarkRow(it.Name) { Tag = it };
            dr.SubItems[0].ForeColor = TextMain;
            dr.AddCell(it.Detail, TextMuted);
            dr.AddCell(it.SizeText, it.SizeBytes > 104857600L ? Amber : TextSoft);
            dr.AddCell(it.StatusText, it.SizeBytes > 0 ? Emerald : TextMuted);
            lvSysClean.Items.Add(dr);
        }
        lvSysClean.EndUpdate();
        ActualizarResumenLimpieza();
    }

    static long LimpiarDirectorioSeguro(string dir, string pattern, bool removeSubdirs)
    {
        long freed = 0;
        if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return 0;
        try
        {
            foreach (string f in Directory.GetFiles(dir, pattern ?? "*"))
            {
                try { long len = new FileInfo(f).Length; File.Delete(f); freed += len; } catch { }
            }
            if (removeSubdirs)
            {
                foreach (string d in Directory.GetDirectories(dir))
                {
                    freed += LimpiarDirectorioSeguro(d, pattern, true);
                    try { Directory.Delete(d, false); } catch { }
                }
            }
        }
        catch { }
        return freed;
    }

    void EjecutarLimpiezaDiscoAsync()
    {
        bool needWinTemp = cleanCheckedSet.Contains("win_sys_temp") && !IsRunningAsAdmin();
        var ids = new HashSet<string>(cleanCheckedSet, StringComparer.OrdinalIgnoreCase);
        if (ids.Count == 0)
        {
            ShowInAppNotice(T("Nada marcado", "Nothing selected"), T("Marca al menos una categoría de caché temporal.", "Select at least one cache category first."));
            return;
        }
        btnCleanRun.Enabled = false;
        SetBanner(T("Limpiando archivos temporales y caché GPU...", "Cleaning temporary files & GPU caches..."), false);

        string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string localLow = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "LocalLow");
        string userTemp = Path.GetTempPath();
        string winTemp = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");

        Action afterAdminOrDirect = delegate
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                long freedTotal = 0;
                if (ids.Contains("win_user_temp")) freedTotal += LimpiarDirectorioSeguro(userTemp, null, true);
                if (ids.Contains("dx_cache")) freedTotal += LimpiarDirectorioSeguro(Path.Combine(localApp, "D3DSCache"), null, true);
                if (ids.Contains("nv_cache"))
                {
                    freedTotal += LimpiarDirectorioSeguro(Path.Combine(localLow, @"NVIDIA\PerDriverVersion\DXCache"), null, true);
                    freedTotal += LimpiarDirectorioSeguro(Path.Combine(localApp, @"NVIDIA\DXCache"), null, true);
                    freedTotal += LimpiarDirectorioSeguro(Path.Combine(localApp, @"NVIDIA\GLCache"), null, true);
                }
                if (ids.Contains("amd_cache"))
                {
                    freedTotal += LimpiarDirectorioSeguro(Path.Combine(localApp, @"AMD\DxCache"), null, true);
                    freedTotal += LimpiarDirectorioSeguro(Path.Combine(localLow, @"AMD\DxCache"), null, true);
                    freedTotal += LimpiarDirectorioSeguro(Path.Combine(localApp, @"AMD\GLCache"), null, true);
                }
                if (ids.Contains("thumbs"))
                    freedTotal += LimpiarDirectorioSeguro(Path.Combine(localApp, @"Microsoft\Windows\Explorer"), "thumbcache_*.db", false);
                if (ids.Contains("recycle"))
                {
                    long recSz = 0;
                    try { var r = new SHQUERYRBINFO { cbSize = Marshal.SizeOf(typeof(SHQUERYRBINFO)) }; if (SHQueryRecycleBinW(null, ref r) == 0) recSz = r.i64Size; } catch { }
                    try { if (SHEmptyRecycleBinW(IntPtr.Zero, null, 0x0007) == 0) freedTotal += recSz; } catch { }
                }
                if (ids.Contains("win_sys_temp") && IsRunningAsAdmin())
                    freedTotal += LimpiarDirectorioSeguro(winTemp, null, true);

                try
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke((Action)(() =>
                        {
                            btnCleanRun.Enabled = true;
                            SetBanner(string.Format(T("✓ Limpieza completada: {0} liberados (archivos bloqueados en uso omitidos).", "✓ Cleanup complete: freed {0} (locked in-use files skipped)."), FormatearBytes(freedTotal)), false);
                            EscanearLimpiezaDiscoAsync();
                        }));
                    }
                }
                catch { }
            });
        };

        if (needWinTemp)
            EjecutarSysAccionConRefresco("win-temp", "", true, delegate { afterAdminOrDirect(); });
        else
            afterAdminOrDirect();
    }

    // --- Startup Manager (HKCU\Run & Startup Folder, reversible via arranque-pausado.txt) ---
    string PausedStartupFile() { return Path.Combine(carpeta, "arranque-pausado.txt"); }
    string PausedStartupDir()  { return Path.Combine(carpeta, "ArranquePausado"); }

    List<StartupItemRow> LeerArranquePausado()
    {
        var list = new List<StartupItemRow>();
        string path = PausedStartupFile();
        if (!File.Exists(path)) return list;
        try
        {
            foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
            {
                string[] parts = line.Split('\t');
                if (parts.Length >= 3)
                {
                    bool isReg = parts[0] == "REG";
                    list.Add(new StartupItemRow
                    {
                        Id = parts[0] + "|" + parts[1],
                        Name = parts[1],
                        Origin = isReg ? @"HKCU\Run" : T("Carpeta Inicio", "Startup Folder"),
                        RawValue = parts[2],
                        IsReg = isReg,
                        Enabled = false
                    });
                }
            }
        }
        catch { }
        return list;
    }

    void GuardarArranquePausado(List<StartupItemRow> paused)
    {
        var sb = new StringBuilder();
        foreach (var it in paused)
            sb.AppendLine((it.IsReg ? "REG" : "DIR") + "\t" + it.Name + "\t" + it.RawValue);
        File.WriteAllText(PausedStartupFile(), sb.ToString(), Encoding.UTF8);
    }

    void CargarArranque()
    {
        sysStartupRows.Clear();
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
            {
                if (k != null)
                {
                    foreach (string valName in k.GetValueNames())
                    {
                        if (string.IsNullOrEmpty(valName)) continue;
                        object val = k.GetValue(valName);
                        sysStartupRows.Add(new StartupItemRow
                        {
                            Id = "REG|" + valName,
                            Name = valName,
                            Origin = @"HKCU\Run",
                            RawValue = val != null ? val.ToString() : "",
                            IsReg = true,
                            Enabled = true
                        });
                    }
                }
            }
        }
        catch { }

        try
        {
            string stDir = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
            if (Directory.Exists(stDir))
            {
                foreach (string f in Directory.GetFiles(stDir))
                {
                    string fn = Path.GetFileName(f);
                    if (fn.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                    sysStartupRows.Add(new StartupItemRow
                    {
                        Id = "DIR|" + fn,
                        Name = Path.GetFileNameWithoutExtension(fn),
                        Origin = T("Carpeta Inicio", "Startup Folder"),
                        RawValue = f,
                        IsReg = false,
                        Enabled = true
                    });
                }
            }
        }
        catch { }

        foreach (var p in LeerArranquePausado()) sysStartupRows.Add(p);

        lvSysStartup.BeginUpdate();
        lvSysStartup.Items.Clear();
        if (sysStartupRows.Count == 0)
        {
            var empty = new DarkRow(T("No hay programas de usuario en el arranque.", "No user startup entries found.")) { Selected = false };
            empty.SubItems[0].ForeColor = Emerald;
            empty.AddCell("HKCU", TextMuted);
            empty.AddCell(T("Limpio", "Clean"), Emerald);
            lvSysStartup.Items.Add(empty);
        }
        else
        {
            for (int i = 0; i < sysStartupRows.Count; i++)
            {
                var it = sysStartupRows[i];
                var dr = new DarkRow(it.Name) { Tag = it, Selected = (i == 0) };
                dr.SubItems[0].ForeColor = it.Enabled ? TextMain : TextMuted;
                dr.AddCell(it.Origin, TextSoft);
                dr.AddCell(it.Enabled ? T("✓ Activo", "✓ Enabled") : T("⏸ Pausado", "⏸ Paused"), it.Enabled ? Emerald : Amber);
                lvSysStartup.Items.Add(dr);
            }
        }
        lvSysStartup.EndUpdate();
        ActualizarBotonesArranque();
    }

    void ActualizarBotonesArranque()
    {
        if (btnStartupToggle == null || lvSysStartup == null) return;
        StartupItemRow sel = null;
        for (int i = 0; i < lvSysStartup.Items.Count; i++)
        {
            if (lvSysStartup.Items[i].Selected) { sel = lvSysStartup.Items[i].Tag as StartupItemRow; break; }
        }
        if (sel == null)
        {
            btnStartupToggle.Text = T("Sin selección", "No entry");
            btnStartupToggle.Enabled = false;
        }
        else
        {
            btnStartupToggle.Text = sel.Enabled ? T("Pausar arranque", "Pause startup") : T("Reactivar", "Re-enable");
            btnStartupToggle.BgNormal = sel.Enabled ? EmberDark : Color.FromArgb(20, 68, 46);
            btnStartupToggle.BgHover  = ControlPaint.Light(btnStartupToggle.BgNormal, 0.14f);
            btnStartupToggle.FgColor  = sel.Enabled ? Color.White : Emerald;
            btnStartupToggle.Enabled  = true;
        }
    }

    void AlternarArranqueSeleccionado()
    {
        StartupItemRow sel = null;
        for (int i = 0; i < lvSysStartup.Items.Count; i++)
        {
            if (lvSysStartup.Items[i].Selected) { sel = lvSysStartup.Items[i].Tag as StartupItemRow; break; }
        }
        if (sel == null) { SetBanner(T("Selecciona un programa de arranque primero.", "Select a startup entry first."), false); return; }

        var paused = LeerArranquePausado();
        try
        {
            if (sel.Enabled)
            {
                if (sel.IsReg)
                {
                    using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                    {
                        if (k != null)
                        {
                            paused.RemoveAll(delegate(StartupItemRow r) { return r.IsReg && string.Equals(r.Name, sel.Name, StringComparison.OrdinalIgnoreCase); });
                            paused.Add(new StartupItemRow { Name = sel.Name, RawValue = sel.RawValue, IsReg = true, Enabled = false });
                            k.DeleteValue(sel.Name, false);
                        }
                    }
                }
                else
                {
                    Directory.CreateDirectory(PausedStartupDir());
                    string fn = Path.GetFileName(sel.RawValue);
                    string dst = Path.Combine(PausedStartupDir(), fn);
                    if (File.Exists(dst)) File.Delete(dst);
                    File.Move(sel.RawValue, dst);
                    paused.RemoveAll(delegate(StartupItemRow r) { return !r.IsReg && string.Equals(r.Name, sel.Name, StringComparison.OrdinalIgnoreCase); });
                    paused.Add(new StartupItemRow { Name = sel.Name, RawValue = dst, IsReg = false, Enabled = false });
                }
                GuardarArranquePausado(paused);
                SetBanner(string.Format(T("⏸ '{0}' pausado del arranque (reversible cuando quieras).", "⏸ '{0}' paused from startup (reversible anytime)."), sel.Name), false);
            }
            else
            {
                if (sel.IsReg)
                {
                    using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                    {
                        if (k != null) k.SetValue(sel.Name, sel.RawValue, RegistryValueKind.String);
                    }
                    paused.RemoveAll(delegate(StartupItemRow r) { return r.IsReg && string.Equals(r.Name, sel.Name, StringComparison.OrdinalIgnoreCase); });
                }
                else
                {
                    string stDir = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                    Directory.CreateDirectory(stDir);
                    string dst = Path.Combine(stDir, Path.GetFileName(sel.RawValue));
                    if (File.Exists(sel.RawValue) && !File.Exists(dst)) File.Move(sel.RawValue, dst);
                    paused.RemoveAll(delegate(StartupItemRow r) { return !r.IsReg && string.Equals(r.Name, sel.Name, StringComparison.OrdinalIgnoreCase); });
                }
                GuardarArranquePausado(paused);
                SetBanner(string.Format(T("✓ '{0}' reactivado en el arranque.", "✓ '{0}' re-enabled at startup."), sel.Name), false);
            }
        }
        catch (Exception ex) { SetBanner(T("Error cambiando arranque: ", "Startup error: ") + ex.Message, false); }
        CargarArranque();
    }

    // --- Network DNS & TCP Latency ---
    string activeNetAdapterName = "";

    void ActualizarPanelRedAsync()
    {
        ThreadPool.QueueUserWorkItem(delegate
        {
            string adName = T("(ninguno activo)", "(none active)");
            string dnsTxt = "--";
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback || ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                    var ip = ni.GetIPProperties();
                    if (ip.GatewayAddresses.Count == 0) continue;
                    adName = ni.Name;
                    var dnsList = new List<string>();
                    foreach (var d in ip.DnsAddresses)
                    {
                        if (d.AddressFamily == AddressFamily.InterNetwork) dnsList.Add(d.ToString());
                    }
                    if (dnsList.Count == 0)
                    {
                        foreach (var d in ip.DnsAddresses) dnsList.Add(d.ToString());
                    }
                    dnsTxt = dnsList.Count > 0 ? string.Join(", ", dnsList.ToArray()) : T("Automático (DHCP)", "Automatic (DHCP)");
                    break;
                }
            }
            catch { }

            int nagleThrot = RegInt(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex", 10);
            bool tcpOpt = (nagleThrot == -1);
            try
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke((Action)(() =>
                    {
                        activeNetAdapterName = adName.StartsWith("(") ? "" : adName;
                        if (lblNetAdapter != null) lblNetAdapter.Text = T("Adaptador: ", "Adapter: ") + adName;
                        if (lblNetDns != null) lblNetDns.Text = T("DNS actual: ", "Current DNS: ") + dnsTxt;
                        if (lblTcpStatus != null)
                        {
                            lblTcpStatus.Text = tcpOpt
                                ? T("Latencia TCP: ✓ Baja latencia aplicada", "TCP Latency: ✓ Low-latency applied")
                                : T("Latencia TCP: Predeterminado de Windows", "TCP Latency: Windows Default");
                            lblTcpStatus.ForeColor = tcpOpt ? Emerald : Amber;
                        }
                        if (btnDnsCf != null && btnDnsGgl != null && btnDnsQ9 != null && btnDnsAuto != null)
                        {
                            bool isCf = dnsTxt.IndexOf("1.1.1.1", StringComparison.Ordinal) >= 0;
                            bool isGgl = dnsTxt.IndexOf("8.8.8.8", StringComparison.Ordinal) >= 0;
                            bool isQ9 = dnsTxt.IndexOf("9.9.9.9", StringComparison.Ordinal) >= 0;
                            btnDnsCf.Text = isCf ? "✓ Cloudflare 1.1.1.1" : "Cloudflare 1.1.1.1";
                            btnDnsCf.Enabled = !isCf && !string.IsNullOrEmpty(activeNetAdapterName);
                            btnDnsGgl.Text = isGgl ? "✓ Google 8.8.8.8" : "Google 8.8.8.8";
                            btnDnsGgl.Enabled = !isGgl && !string.IsNullOrEmpty(activeNetAdapterName);
                            btnDnsQ9.Text = isQ9 ? "✓ Quad9 9.9.9.9" : "Quad9 9.9.9.9";
                            btnDnsQ9.Enabled = !isQ9 && !string.IsNullOrEmpty(activeNetAdapterName);
                            btnDnsAuto.Enabled = (isCf || isGgl || isQ9) && !string.IsNullOrEmpty(activeNetAdapterName);
                            btnDnsAuto.Text = !btnDnsAuto.Enabled && !string.IsNullOrEmpty(activeNetAdapterName)
                                ? T("✓ Auto / Router", "✓ Auto / Router")
                                : T("Auto (DHCP)", "Auto (DHCP)");
                        }
                        if (btnTcpApply != null && btnTcpRevert != null)
                        {
                            btnTcpApply.Text = tcpOpt ? T("✓ TCP aplicado", "✓ TCP applied") : T("Aplicar TCP (Admin)", "Apply TCP (Admin)");
                            btnTcpApply.Enabled = !tcpOpt;
                            btnTcpRevert.Text = tcpOpt ? T("Restaurar TCP (Admin)", "Revert TCP (Admin)") : T("Predeterminado", "Default");
                            btnTcpRevert.Enabled = tcpOpt;
                        }
                    }));
                }
            }
            catch { }
        });
    }

    void CambiarDnsPreset(string preset)
    {
        if (string.IsNullOrEmpty(activeNetAdapterName))
        {
            ShowInAppNotice(T("Adaptador de red", "Network Adapter"), T("No se detectó adaptador Ethernet o Wi-Fi activo con salida a internet.", "No active Ethernet/Wi-Fi adapter detected."));
            return;
        }
        EjecutarSysAccionConRefresco("dns", activeNetAdapterName + "|" + preset, true, delegate { ActualizarPanelRedAsync(); });
    }

    // --- Privacy & UWP Bloatware ---
    void CargarPrivacidad()
    {
        sysPrivRows.Clear();
        int bing = RegInt(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 0);
        int subs1 = RegInt(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338389Enabled", 1);
        int subs2 = RegInt(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SystemPaneSuggestionsEnabled", 1);
        int cop   = RegInt(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Windows\Windows Copilot", "TurnOffWindowsCopilot", 0);
        int bgApp = RegInt(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", 0);
        int doVal = RegInt(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization", "DODownloadMode", -1);
        int telVal = RegInt(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", -1);

        sysPrivRows.Add(new PrivItemRow { Id = "bing_search", Name = T("Desactivar búsqueda web Bing en Menú Inicio", "Disable Bing Web Search in Start Menu"), Scope = "HKCU", NeedsAdmin = false, Applied = (bing == 1) });
        sysPrivRows.Add(new PrivItemRow { Id = "win_ads", Name = T("Desactivar sugerencias, anuncios y trucos de Windows", "Disable Windows tips, ads & suggestions"), Scope = "HKCU", NeedsAdmin = false, Applied = (subs1 == 0 && subs2 == 0) });
        sysPrivRows.Add(new PrivItemRow { Id = "copilot_off", Name = T("Desactivar Windows Copilot en tu cuenta", "Disable Windows Copilot for your user"), Scope = "HKCU", NeedsAdmin = false, Applied = (cop == 1) });
        sysPrivRows.Add(new PrivItemRow { Id = "bg_uwp", Name = T("Bloquear apps Microsoft Store en 2º plano", "Block UWP Store apps from running in background"), Scope = "HKCU", NeedsAdmin = false, Applied = (bgApp == 1) });
        sysPrivRows.Add(new PrivItemRow { Id = "delivery_opt", Name = T("Desactivar P2P de Windows Update (subidas)", "Disable Windows Update P2P uploads"), Scope = "Admin", NeedsAdmin = true, Applied = (doVal == 0) });
        sysPrivRows.Add(new PrivItemRow { Id = "telemetry_off", Name = T("Minimizar Telemetría y servicio DiagTrack", "Minimize Telemetry & DiagTrack service"), Scope = "Admin", NeedsAdmin = true, Applied = (telVal == 0) });

        lvSysPriv.BeginUpdate();
        lvSysPriv.Items.Clear();
        for (int i = 0; i < sysPrivRows.Count; i++)
        {
            var it = sysPrivRows[i];
            var dr = new DarkRow(it.Name) { Tag = it, Selected = (i == 0) };
            dr.SubItems[0].ForeColor = TextMain;
            dr.AddCell(it.Scope, it.NeedsAdmin ? Amber : IceBlue);
            dr.AddCell(it.Applied ? T("✓ Aplicado", "✓ Applied") : T("Original", "Default"), it.Applied ? Emerald : TextMuted);
            lvSysPriv.Items.Add(dr);
        }
        lvSysPriv.EndUpdate();
        ActualizarBotonesPrivacidad();
    }

    void ActualizarBotonesPrivacidad()
    {
        if (btnPrivApply == null || btnPrivRevert == null || lvSysPriv == null) return;
        PrivItemRow sel = null;
        for (int i = 0; i < lvSysPriv.Items.Count; i++)
        {
            if (lvSysPriv.Items[i].Selected) { sel = lvSysPriv.Items[i].Tag as PrivItemRow; break; }
        }
        if (sel == null)
        {
            btnPrivApply.Enabled = btnPrivRevert.Enabled = false;
            return;
        }
        btnPrivApply.Text  = sel.Applied ? T("✓ Aplicado", "✓ Applied") : T("Aplicar", "Apply");
        btnPrivApply.Enabled = !sel.Applied;
        btnPrivRevert.Text = sel.Applied ? T("Revertir", "Revert") : T("Original", "Default");
        btnPrivRevert.Enabled = sel.Applied;
    }

    static void RegSetDword(RegistryKey root, string subKey, string name, int val)
    {
        using (var k = root.CreateSubKey(subKey))
        {
            if (k != null) k.SetValue(name, val, RegistryValueKind.DWord);
        }
    }

    static void RegDelValue(RegistryKey root, string subKey, string name)
    {
        using (var k = root.OpenSubKey(subKey, true))
        {
            if (k != null) k.DeleteValue(name, false);
        }
    }

    void AplicarPrivacidadSeleccionada(bool revert)
    {
        PrivItemRow sel = null;
        for (int i = 0; i < lvSysPriv.Items.Count; i++)
        {
            if (lvSysPriv.Items[i].Selected) { sel = lvSysPriv.Items[i].Tag as PrivItemRow; break; }
        }
        if (sel == null) return;

        if (!sel.NeedsAdmin)
        {
            try
            {
                if (sel.Id == "bing_search")
                {
                    if (revert) RegDelValue(Registry.CurrentUser, @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions");
                    else RegSetDword(Registry.CurrentUser, @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 1);
                }
                else if (sel.Id == "win_ads")
                {
                    string p = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
                    int v = revert ? 1 : 0;
                    RegSetDword(Registry.CurrentUser, p, "SubscribedContent-338389Enabled", v);
                    RegSetDword(Registry.CurrentUser, p, "SubscribedContent-310093Enabled", v);
                    RegSetDword(Registry.CurrentUser, p, "SystemPaneSuggestionsEnabled", v);
                    RegSetDword(Registry.CurrentUser, p, "SoftLandingEnabled", v);
                }
                else if (sel.Id == "copilot_off")
                {
                    if (revert) RegDelValue(Registry.CurrentUser, @"Software\Policies\Microsoft\Windows\Windows Copilot", "TurnOffWindowsCopilot");
                    else RegSetDword(Registry.CurrentUser, @"Software\Policies\Microsoft\Windows\Windows Copilot", "TurnOffWindowsCopilot", 1);
                }
                else if (sel.Id == "bg_uwp")
                {
                    RegSetDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", revert ? 0 : 1);
                }
                SetBanner((revert ? T("✓ Revertido: ", "✓ Reverted: ") : T("✓ Aplicado: ", "✓ Applied: ")) + sel.Name, false);
            }
            catch (Exception ex) { SetBanner(T("Error HKCU: ", "HKCU error: ") + ex.Message, false); }
            CargarPrivacidad();
            return;
        }

        string arg = sel.Id == "delivery_opt"
            ? (revert ? "delivery_revert" : "delivery_apply")
            : (revert ? "telemetry_revert" : "telemetry_apply");
        EjecutarSysAccionConRefresco("priv-hklm", arg, true, delegate { CargarPrivacidad(); });
    }

    static readonly Dictionary<string, string> SafeBloatNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        { "Clipchamp.Clipchamp", "Clipchamp (Editor vídeo)" },
        { "Microsoft.549981C3F5F10", "Cortana" },
        { "Microsoft.BingNews", "Microsoft Noticias / News" },
        { "Microsoft.BingWeather", "Tiempo / Weather" },
        { "Microsoft.GetHelp", "Obtener ayuda / Get Help" },
        { "Microsoft.Getstarted", "Sugerencias / Microsoft Tips" },
        { "Microsoft.People", "Contactos / People" },
        { "Microsoft.PowerAutomateDesktop", "Power Automate Desktop" },
        { "Microsoft.Todos", "Microsoft To Do" },
        { "Microsoft.WindowsFeedbackHub", "Centro de opiniones" },
        { "Microsoft.YourPhone", "Enlace Móvil / Phone Link" },
        { "MicrosoftTeams", "Microsoft Teams (Personal)" },
        { "MSTeams", "Microsoft Teams (Nuevo)" },
        { "Microsoft.ZuneMusic", "Groove / Reproductor heredado" },
        { "Microsoft.ZuneVideo", "Películas y TV" },
        { "Microsoft.Copilot", "Microsoft Copilot App" }
    };

    void ToggleBloatRowAt(int idx)
    {
        if (idx < 0 || idx >= lvSysBloat.Items.Count) return;
        var it = lvSysBloat.Items[idx].Tag as BloatItemRow;
        if (it == null) return;
        if (bloatCheckedSet.Contains(it.Package)) bloatCheckedSet.Remove(it.Package);
        else bloatCheckedSet.Add(it.Package);
        lvSysBloat.FocusedIndex = idx;
        ActualizarBotonesBloat();
        ActualizarTextosEstado();
        lvSysBloat.Invalidate();
    }

    void ActualizarBotonesBloat()
    {
        int cnt = bloatCheckedSet.Count;
        bool allOn = sysBloatRows.Count > 0;
        foreach (var it in sysBloatRows) { if (!bloatCheckedSet.Contains(it.Package)) { allOn = false; break; } }
        if (btnBloatMarkAll != null)
        {
            btnBloatMarkAll.Text = allOn ? T("Desmarcar todas", "Unselect all") : T("Marcar todas", "Select all");
            btnBloatMarkAll.Enabled = sysBloatRows.Count > 0 && !bloatScanning;
        }
        if (btnBloatRemove != null)
        {
            btnBloatRemove.Text = cnt > 0 ? string.Format(T("Quitar ({0})", "Remove ({0})"), cnt) : T("Quitar", "Remove");
            btnBloatRemove.Enabled = cnt > 0 && !bloatScanning;
        }
    }

    void EscanearBloatwareAsync()
    {
        if (bloatScanning) return;
        bloatScanning = true;
        if (btnBloatScan != null) btnBloatScan.Enabled = false;

        ThreadPool.QueueUserWorkItem(delegate
        {
            var found = new List<BloatItemRow>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool usedReg = false;
            try
            {
                using (var rk = Registry.CurrentUser.OpenSubKey(@"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages", false))
                {
                    if (rk != null)
                    {
                        usedReg = true;
                        foreach (string sub in rk.GetSubKeyNames())
                        {
                            int us = sub.IndexOf('_');
                            string pkg = us > 0 ? sub.Substring(0, us) : sub;
                            string disp;
                            if (SafeBloatNames.TryGetValue(pkg, out disp) && seen.Add(pkg))
                                found.Add(new BloatItemRow { Package = pkg, Display = disp, StatusText = T("Instalada", "Installed") });
                        }
                    }
                }
            }
            catch { }

            if (!usedReg)
            {
                int ec; string outTxt;
                RunToolSilent("powershell.exe", "-NoProfile -NonInteractive -Command \"Get-AppxPackage | Select-Object -ExpandProperty Name\"", out ec, out outTxt);
                if (!string.IsNullOrEmpty(outTxt))
                {
                    foreach (string raw in outTxt.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        string n = raw.Trim();
                        string disp;
                        if (SafeBloatNames.TryGetValue(n, out disp) && seen.Add(n))
                            found.Add(new BloatItemRow { Package = n, Display = disp, StatusText = T("Instalada", "Installed") });
                    }
                }
            }
            try
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke((Action)(() =>
                    {
                        bloatScanning = false;
                        if (btnBloatScan != null) btnBloatScan.Enabled = true;
                        sysBloatRows.Clear();
                        sysBloatRows.AddRange(found);
                        bloatCheckedSet.Clear();
                        lvSysBloat.BeginUpdate();
                        lvSysBloat.Items.Clear();
                        if (found.Count == 0)
                        {
                            var empty = new DarkRow(T("No se detectó bloatware opcional instalado.", "No optional bloatware detected.")) { Selected = false };
                            empty.SubItems[0].ForeColor = Emerald;
                            empty.AddCell(T("Limpio", "Clean"), Emerald);
                            lvSysBloat.Items.Add(empty);
                        }
                        else
                        {
                            foreach (var it in found)
                            {
                                var dr = new DarkRow(it.Display) { Tag = it };
                                dr.SubItems[0].ForeColor = TextMain;
                                dr.AddCell(it.StatusText, TextSoft);
                                lvSysBloat.Items.Add(dr);
                            }
                        }
                        lvSysBloat.EndUpdate();
                        ActualizarBotonesBloat();
                        ActualizarTextosEstado();
                        if (activeTab == 2 && sysSubTab == 4)
                            SetBanner(string.Format(T("✓ Detectadas {0} apps UWP opcionales.", "✓ Detected {0} optional UWP apps."), found.Count), false);
                    }));
                }
            }
            catch { bloatScanning = false; }
        });
    }

    void ConfirmarDesinstalarBloatware()
    {
        if (bloatCheckedSet.Count == 0)
        {
            ShowInAppNotice(T("Nada marcado", "Nothing selected"), T("Marca las apps opcionales que quieras quitar de tu usuario.", "Check the optional apps you want to remove."));
            return;
        }
        var names = new List<string>();
        foreach (var it in sysBloatRows) { if (bloatCheckedSet.Contains(it.Package)) names.Add("• " + it.Display); }
        ShowInAppModal(
            T("Confirmar desinstalación", "Confirm uninstall"),
            T("Vas a quitar estas apps de tu cuenta de Windows (puedes reinstalarlas luego desde Microsoft Store):", "Remove these apps from your Windows account (reinstallable from Store anytime):") + "\n\n" + string.Join("\n", names.ToArray()),
            T("Sí, quitarlas", "Yes, remove"), delegate { EjecutarDesinstalarBloatwareAsync(); },
            null, null,
            T("Cancelar", "Cancel"), null);
    }

    void EjecutarDesinstalarBloatwareAsync()
    {
        var pkgs = new List<string>(bloatCheckedSet);
        btnBloatRemove.Enabled = false;
        SetBanner(T("Desinstalando apps seleccionadas...", "Removing selected apps..."), false);

        ThreadPool.QueueUserWorkItem(delegate
        {
            int removed = 0;
            foreach (string pkg in pkgs)
            {
                if (!SafeBloatNames.ContainsKey(pkg)) continue;
                int ec; string outTxt;
                RunToolSilent("powershell.exe", "-NoProfile -NonInteractive -Command \"Get-AppxPackage -Name '" + pkg + "' | Remove-AppxPackage -ErrorAction SilentlyContinue\"", out ec, out outTxt);
                if (ec == 0) removed++;
            }
            try
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke((Action)(() =>
                    {
                        btnBloatRemove.Enabled = true;
                        SetBanner(string.Format(T("✓ Completado: {0} app(s) UWP quitadas.", "✓ Done: removed {0} UWP app(s)."), removed), false);
                        EscanearBloatwareAsync();
                    }));
                }
            }
            catch { }
        });
    }

    // --- Shared Elevated System Action Runner ---
    void EjecutarSysAccionConRefresco(string action, string arg, bool needsAdmin, Action onSuccess)
    {
        Process elevatedHelper = null;
        string tempOut = null;
        string startNotice = null;

        if (needsAdmin && !IsRunningAsAdmin())
        {
            tempOut = Path.Combine(Path.GetTempPath(), "vramopt_sys_" + Guid.NewGuid().ToString("N") + ".txt");
            string safeArg = (arg ?? "").Replace("\"", "");
            string argLine = string.Format("--sys-action \"{0}\" \"{1}\" \"{2}\"", action, safeArg, tempOut);
            string exeTarget = !string.IsNullOrEmpty(exeFilePath) && File.Exists(exeFilePath)
                ? exeFilePath
                : Process.GetCurrentProcess().MainModule.FileName;
            var psi = new ProcessStartInfo(exeTarget, argLine)
            {
                UseShellExecute = true,
                Verb = "runas",
                WorkingDirectory = carpeta,
                WindowStyle = ProcessWindowStyle.Hidden,
                ErrorDialog = true,
                ErrorDialogParentHandle = IsHandleCreated ? Handle : IntPtr.Zero
            };
            try
            {
                elevatedHelper = Process.Start(psi);
            }
            catch (Win32Exception ex)
            {
                startNotice = ex.NativeErrorCode == 1223
                    ? T("Permiso de Administrador cancelado.", "Administrator permission canceled.")
                    : T("No se pudo elevar a Administrador: ", "Could not elevate to Admin: ") + ex.Message;
            }
            catch (Exception ex) { startNotice = ex.Message; }

            if (elevatedHelper == null)
            {
                if (!string.IsNullOrEmpty(startNotice)) SetBanner(startNotice, false);
                return;
            }
        }

        SetBanner(T("Aplicando ajuste del sistema...", "Applying system action..."), false);
        ThreadPool.QueueUserWorkItem(delegate
        {
            string res = "ERR|Error";
            try
            {
                if (elevatedHelper != null)
                {
                    try { elevatedHelper.WaitForExit(20000); }
                    finally { elevatedHelper.Dispose(); }
                    if (!string.IsNullOrEmpty(tempOut) && File.Exists(tempOut))
                    {
                        res = File.ReadAllText(tempOut, Encoding.UTF8).Trim();
                        try { File.Delete(tempOut); } catch { }
                    }
                }
                else
                {
                    res = EjecutarSysActionWorker(action, arg);
                }
            }
            catch (Exception ex) { res = "ERR|" + ex.Message; }

            try
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke((Action)(() =>
                    {
                        bool ok = res.StartsWith("OK|", StringComparison.OrdinalIgnoreCase);
                        string msg = res.Length > 4 ? res.Substring(res.IndexOf('|') + 1) : res;
                        SetBanner((ok ? "✓ " : "✗ ") + msg, false);
                        if (onSuccess != null) onSuccess();
                    }));
                }
            }
            catch { }
        });
    }

    static int RunToolSilent(string exe, string arguments, out int exitCode, out string output)
    {
        exitCode = -1;
        output = "";
        try
        {
            var psi = new ProcessStartInfo(exe, arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using (var p = Process.Start(psi))
            {
                string so = p.StandardOutput.ReadToEnd();
                string se = p.StandardError.ReadToEnd();
                p.WaitForExit(15000);
                exitCode = p.ExitCode;
                output = string.IsNullOrEmpty(so) ? se : so;
                return exitCode;
            }
        }
        catch (Exception ex) { output = ex.Message; return -1; }
    }

    static string EjecutarSysActionWorker(string action, string arg)
    {
        string exeLoc = typeof(VramOptimizerForm).Assembly.Location;
        string baseDir = Path.GetDirectoryName(exeLoc) ?? AppDomain.CurrentDomain.BaseDirectory;
        bool es = ResolveEsEspanol(ReadLangPrefFromDisk(baseDir));
        try
        {
            if (action == "vram-reserve")
            {
                const string memReg = @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers\MemoryManager";
                const string valFrag = "VideoMemoryFragmentationBuffer";
                const string valCap = "ProcessBudgetCapBuffer";
                if (arg == "reset")
                {
                    using (var rk = Registry.LocalMachine.OpenSubKey(memReg, true))
                    {
                        if (rk != null)
                        {
                            rk.DeleteValue(valFrag, false);
                            rk.DeleteValue(valCap, false);
                            if (rk.ValueCount == 0 && rk.SubKeyCount == 0)
                            {
                                using (var gd = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", true))
                                {
                                    if (gd != null) try { gd.DeleteSubKey("MemoryManager", false); } catch { }
                                }
                            }
                        }
                    }
                    return es
                        ? "OK|Reserva VRAM restaurada a fábrica de Windows (10%/5%). Reinicia el PC para aplicar."
                        : "OK|VRAM reserve restored to Windows defaults (10%/5%). Reboot PC to apply.";
                }
                string[] ps = (arg ?? "").Split('|');
                int fPct, cPct;
                if (ps.Length == 3 && ps[0] == "set" && int.TryParse(ps[1], out fPct) && int.TryParse(ps[2], out cPct) && fPct >= 0 && fPct <= 10 && cPct >= 0 && cPct <= 5)
                {
                    RegSetDword(Registry.LocalMachine, memReg, valFrag, fPct);
                    RegSetDword(Registry.LocalMachine, memReg, valCap, cPct);
                    return string.Format(
                        es ? "OK|Reserva VRAM ajustada ({0}% / {1}%). Reinicia el PC para aplicar el nuevo tope."
                           : "OK|VRAM reserve set ({0}% / {1}%). Reboot PC to apply new budget.",
                        fPct, cPct);
                }
                return "ERR|Invalid VRAM reserve args";
            }
            if (action == "power")
            {
                int ec; string outTxt;
                if (arg == "high")
                {
                    RunToolSilent("powercfg.exe", "/setactive 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c", out ec, out outTxt);
                    return ec == 0 ? (es ? "OK|Plan Alto rendimiento activado." : "OK|High Performance plan active.") : ("ERR|" + outTxt.Trim());
                }
                if (arg == "bal")
                {
                    RunToolSilent("powercfg.exe", "/setactive 381b4222-6f62-441a-9688-e04b5c1c9f83", out ec, out outTxt);
                    return ec == 0 ? (es ? "OK|Plan Equilibrado restaurado." : "OK|Balanced plan active.") : ("ERR|" + outTxt.Trim());
                }
                if (arg == "ult")
                {
                    RunToolSilent("powercfg.exe", "/setactive e9a42b02-d5df-448d-aa00-03f14749eb61", out ec, out outTxt);
                    if (ec != 0)
                    {
                        RunToolSilent("powercfg.exe", "/duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61", out ec, out outTxt);
                        var m = Regex.Match(outTxt ?? "", @"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}");
                        if (m.Success) RunToolSilent("powercfg.exe", "/setactive " + m.Value, out ec, out outTxt);
                    }
                    return ec == 0 ? (es ? "OK|Plan Máximo rendimiento activado." : "OK|Ultimate Performance plan active.") : ("ERR|" + outTxt.Trim());
                }
            }
            else if (action == "hiber")
            {
                int ec; string outTxt;
                bool off = (arg == "off");
                RunToolSilent("powercfg.exe", off ? "/h off" : "/h on", out ec, out outTxt);
                if (ec == 0) return off ? (es ? "OK|Hibernación desactivada y hiberfil.sys eliminado." : "OK|Hibernation disabled and hiberfil.sys freed.") : (es ? "OK|Hibernación reactivada." : "OK|Hibernation re-enabled.");
                return "ERR|" + (outTxt ?? "").Trim();
            }
            else if (action == "dns")
            {
                string[] parts = (arg ?? "").Split('|');
                if (parts.Length < 2) return "ERR|Args";
                string iface = parts[0].Replace("\"", "");
                if (string.IsNullOrEmpty(iface)) return "ERR|No adapter";
                int ec; string outTxt;
                if (parts[1] == "auto")
                {
                    RunToolSilent("netsh.exe", "interface ip set dns name=\"" + iface + "\" source=dhcp", out ec, out outTxt);
                    RunToolSilent("ipconfig.exe", "/flushdns", out ec, out outTxt);
                    return es ? "OK|DNS restaurado a Automático (DHCP)." : "OK|DNS restored to Automatic (DHCP).";
                }
                if (parts.Length >= 3 && (parts[1] == "1.1.1.1" || parts[1] == "8.8.8.8" || parts[1] == "9.9.9.9"))
                {
                    RunToolSilent("netsh.exe", "interface ip set dns name=\"" + iface + "\" static " + parts[1] + " primary", out ec, out outTxt);
                    RunToolSilent("netsh.exe", "interface ip add dns name=\"" + iface + "\" " + parts[2] + " index=2", out ec, out outTxt);
                    RunToolSilent("ipconfig.exe", "/flushdns", out ec, out outTxt);
                    return string.Format(es ? "OK|DNS cambiado a {0} / {1}." : "OK|DNS set to {0} / {1}.", parts[1], parts[2]);
                }
                return "ERR|DNS";
            }
            else if (action == "tcp")
            {
                bool revert = (arg == "revert");
                string mmPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
                RegSetDword(Registry.LocalMachine, mmPath, "NetworkThrottlingIndex", revert ? 10 : -1);
                RegSetDword(Registry.LocalMachine, mmPath, "SystemResponsiveness", revert ? 20 : 0);
                using (var ifRoot = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces", true))
                {
                    if (ifRoot != null)
                    {
                        foreach (string sub in ifRoot.GetSubKeyNames())
                        {
                            using (var sk = ifRoot.OpenSubKey(sub, true))
                            {
                                if (sk == null) continue;
                                string dhcp = sk.GetValue("DhcpIPAddress") != null ? sk.GetValue("DhcpIPAddress").ToString() : "";
                                string stIp = sk.GetValue("IPAddress") is string[] ? string.Join("", (string[])sk.GetValue("IPAddress")) : "";
                                if (string.IsNullOrEmpty(dhcp) && string.IsNullOrEmpty(stIp)) continue;
                                if (revert)
                                {
                                    sk.DeleteValue("TcpAckFrequency", false);
                                    sk.DeleteValue("TCPNoDelay", false);
                                }
                                else
                                {
                                    sk.SetValue("TcpAckFrequency", 1, RegistryValueKind.DWord);
                                    sk.SetValue("TCPNoDelay", 1, RegistryValueKind.DWord);
                                }
                            }
                        }
                    }
                }
                return revert
                    ? (es ? "OK|Parámetros TCP restaurados al valor de Windows." : "OK|TCP parameters reverted to Windows defaults.")
                    : (es ? "OK|Baja latencia TCP aplicada (TCPNoDelay + Throttling OFF)." : "OK|Low-latency TCP applied (TCPNoDelay + Throttling OFF).");
            }
            else if (action == "priv-hklm")
            {
                if (arg == "delivery_apply")
                {
                    RegSetDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization", "DODownloadMode", 0);
                    return es ? "OK|Subidas P2P de Windows Update desactivadas." : "OK|Windows Update P2P uploads disabled.";
                }
                if (arg == "delivery_revert")
                {
                    RegDelValue(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization", "DODownloadMode");
                    return es ? "OK|Delivery Optimization restaurado." : "OK|Delivery Optimization reverted.";
                }
                if (arg == "telemetry_apply")
                {
                    RegSetDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 0);
                    int ec; string o;
                    RunToolSilent("sc.exe", "config DiagTrack start= disabled", out ec, out o);
                    RunToolSilent("net.exe", "stop DiagTrack", out ec, out o);
                    return es ? "OK|Telemetría reducida y servicio DiagTrack detenido." : "OK|Telemetry minimized and DiagTrack stopped.";
                }
                if (arg == "telemetry_revert")
                {
                    RegDelValue(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry");
                    int ec; string o;
                    RunToolSilent("sc.exe", "config DiagTrack start= demand", out ec, out o);
                    return es ? "OK|Telemetría restaurada a predeterminado." : "OK|Telemetry reverted to default.";
                }
            }
            else if (action == "win-temp")
            {
                string winTemp = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");
                long freed = LimpiarDirectorioSeguro(winTemp, null, true);
                return "OK|" + string.Format(es ? "Temporales de Windows limpiados ({0})." : "Windows Temp cleaned ({0}).", FormatearBytes(freed));
            }
        }
        catch (Exception ex) { return "ERR|" + ex.Message; }
        return "ERR|Unknown";
    }

    void BuildSecurityView()
    {
        lblSecHdr = new Label
        {
            Text = T("Seguridad y funcionamiento", "Security & Verification"),
            Font = new Font("Segoe UI Semibold", 14.5f),
            ForeColor = TextMain, BackColor = Color.Transparent, AutoSize = true, UseMnemonic = false, Location = new Point(18, 12)
        };
        lblSecSub = new Label
        {
            Text = T("Sin internet, sin telemetría y con código legible. Todo es reversible en 1 clic.",
                     "Zero network calls, zero telemetry, readable source code. Everything is 1-click reversible."),
            Font = new Font("Segoe UI", 9f), ForeColor = TextMuted, BackColor = Color.Transparent,
            AutoSize = true, UseMnemonic = false, Location = new Point(18, 42)
        };

        // 3-column summary strip
        lblSecMeta1Val = MakeSecMeta(T("PERMISOS", "PERMISSIONS"), T("HKCU + Admin puntual", "HKCU + on-demand UAC"), 18);
        lblSecMeta3Val = MakeSecMeta(T("LICENCIA", "LICENSE"), "GNU GPL v3.0 (Open Source)", 270);
        lblSecMeta4Val = MakeSecMeta("SHA-256", "--", 520);

        pnlSecChecksCard = new RoundPanel { Radius = 12, FillColor = BgCard, BorderColor = BorderCol };
        AddSecCheckRow(pnlSecChecksCard, 16,
            T("Qué significa HKCU y UAC puntual", "HKCU & on-demand UAC"),
            T("HKEY_CURRENT_USER: optimiza tu usuario sin riesgo. Acciones avanzadas en Sistema o RAM profunda piden Admin solo al pulsarlas.",
              "HKEY_CURRENT_USER optimizes your user safely. Advanced System/Deep RAM tools only ask Admin when triggered."));
        AddSecCheckRow(pnlSecChecksCard, 96,
            T("Limpieza de RAM segura y profunda", "Safe & deep RAM cleaning"),
            T("Recorta memoria dormida sin cerrar apps. La limpieza profunda vacía caché Standby de Windows vía APIs nativas.",
              "Trims dormant RAM safely. Deep mode purges Windows Standby cache using native NT APIs."));
        AddSecCheckRow(pnlSecChecksCard, 176,
            T("Protección de juegos y sistema", "Game & OS guard"),
            T("Tu juego activo, la app en uso y procesos del sistema no cerrables están protegidos y nunca se cierran sin confirmarlo.",
              "Active games, your foreground app, and uncloseable system processes are protected automatically."));
        AddSecCheckRow(pnlSecChecksCard, 256,
            T("100% Open Source (GPL-3.0)", "100% Open Source (GPL-3.0)"),
            T("Código libre auditable en 'fuente'. Todo se ejecuta con APIs nativas de Windows sin procesos ocultos (~15 MB RAM).",
              "Open-source under GPL-3.0 inside 'fuente'. Uses native Windows APIs with zero bloat (~15 MB RAM)."));

        pnlSecRightCard = new RoundPanel { Radius = 12, FillColor = BgCard, BorderColor = BorderCol };
        var rTitle = new Label
        {
            Text = T("¿Quieres verificar archivos?", "Verify & inspect files"),
            Font = new Font("Segoe UI Semibold", 10.5f), ForeColor = TextMain, BackColor = Color.Transparent,
            AutoSize = true, Location = new Point(16, 16)
        };
        var rSub = new Label
        {
            Text = T("Abre la carpeta local, copia el SHA-256 del ejecutable o consulta la licencia.",
                     "Open the local folder, copy the executable SHA-256 hash, or view the license."),
            Font = new Font("Segoe UI", 8.25f), ForeColor = TextMuted, BackColor = Color.Transparent,
            AutoSize = false, Location = new Point(16, 40), Size = new Size(280, 36)
        };
        btnOpenFolder = MakePillBtn(T("Abrir carpeta del programa", "Open app folder"), BtnSlate, TextMain, 16, 88, 280, 34);
        btnCopySha    = MakePillBtn(T("Copiar huella SHA-256", "Copy SHA-256 hash"), BtnSlate, IceBlue, 16, 130, 280, 34);
        btnViewLicense = MakePillBtn(T("Ver licencia", "View license"), BtnSlate, TextSoft, 16, 172, 280, 34);

        btnOpenFolder.Click += delegate { try { Process.Start(new ProcessStartInfo(carpeta) { UseShellExecute = true }); } catch { } };
        btnCopySha.Click += delegate
        {
            try { Clipboard.SetText(exeSha256); SetBanner(T("✓ Huella SHA-256 copiada al portapapeles.", "✓ SHA-256 hash copied to clipboard."), false); } catch { }
        };
        btnViewLicense.Click += delegate
        {
            string licTxt = File.Exists(Path.Combine(carpeta, "LICENSE.txt"))
                ? File.ReadAllText(Path.Combine(carpeta, "LICENSE.txt"), Encoding.UTF8)
                : "VRAM & RAM Optimizer by cloyenn — Copyright (c) 2026 cloyenn. All Rights Reserved.";
            ShowInAppNotice(T("Licencia", "License"), licTxt);
        };

        pnlSecRightCard.Controls.AddRange(new Control[] { rTitle, rSub, btnOpenFolder, btnCopySha, btnViewLicense });
        pnlViewSec.Controls.AddRange(new Control[] { lblSecHdr, lblSecSub, pnlSecChecksCard, pnlSecRightCard });
    }

    Label MakeSecMeta(string title, string val, int x)
    {
        var lt = new Label { Text = title, Font = new Font("Segoe UI Semibold", 7.25f), ForeColor = TextMuted, BackColor = Color.Transparent, AutoSize = true, Location = new Point(x, 74) };
        var lv = new Label { Text = val, Font = new Font("Segoe UI Semibold", 9.25f), ForeColor = TextMain, BackColor = Color.Transparent, AutoSize = false, AutoEllipsis = true, Location = new Point(x, 90), Size = new Size(190, 20) };
        pnlViewSec.Controls.AddRange(new Control[] { lt, lv });
        return lv;
    }

    void AddSecCheckRow(RoundPanel parent, int y, string title, string desc)
    {
        var dot = new RoundPanel { Radius = 12, FillColor = Color.FromArgb(20, 48, 36), BorderColor = Color.FromArgb(38, 120, 84), Size = new Size(24, 24), Location = new Point(16, y + 6) };
        var ck = new Label { Text = "✓", Font = new Font(UiFont, 9f, FontStyle.Bold), ForeColor = Emerald, BackColor = Color.Transparent, AutoSize = true, Location = new Point(4, 3) };
        dot.Controls.Add(ck);
        var lt = new Label { Text = title, Font = new Font(UiFont, 9.5f, FontStyle.Bold), ForeColor = TextMain, BackColor = Color.Transparent, AutoSize = true, Location = new Point(52, y) };
        var ld = new Label { Text = desc, Font = new Font(UiFont, 8.25f), ForeColor = TextMuted, BackColor = Color.Transparent, AutoSize = false, Location = new Point(52, y + 20), Size = new Size(510, 38), Tag = "sec_desc" };
        var sep = new Panel { BackColor = BorderCol, Height = 1, Location = new Point(16, y + 66), Size = new Size(540, 1), Tag = "sec_sep" };
        parent.Controls.AddRange(new Control[] { dot, lt, ld, sep });
    }

    void BuildModalOverlay()
    {
        pnlModalOverlay = new DoubleBufferedPanel { BackColor = Color.FromArgb(14, 14, 18), Visible = false };
        pnlModalCard = new RoundPanel
        {
            Radius = 14, FillColor = Color.FromArgb(24, 24, 30), BorderColor = Color.FromArgb(62, 62, 74),
            TopOrangeBar = true, Size = new Size(520, 320)
        };
        lblModalTitle = new Label
        {
            Text = "", Font = new Font(UiFont, 11.25f, FontStyle.Bold), ForeColor = TextMain,
            BackColor = Color.Transparent, AutoSize = false, AutoEllipsis = true, UseMnemonic = false,
            Location = new Point(18, 14), Size = new Size(484, 24)
        };
        pnlModalBodyHost = new Panel
        {
            BackColor = Color.Transparent, AutoScroll = false, Location = new Point(18, 42), Size = new Size(484, 180)
        };
        pnlModalBodyHost.HandleCreated += delegate { try { SetWindowTheme(pnlModalBodyHost.Handle, "DarkMode_Explorer", null); } catch { } };
        lblModalBody = new Label
        {
            Text = "", Font = new Font(UiFont, 9.25f), ForeColor = TextSoft,
            BackColor = Color.Transparent, AutoSize = false, UseMnemonic = false,
            Margin = Padding.Empty, Padding = Padding.Empty, Location = new Point(0, 0), Size = new Size(484, 180)
        };
        pnlModalBodyHost.Controls.Add(lblModalBody);

        btnModalOk     = MakePillBtn(T("Entendido", "OK"), Ember, Color.FromArgb(14, 14, 16), 418, 286, 120, 34);
        btnModalOk.HasBorder = false;
        btnModalAlt    = MakePillBtn("", BtnSlate, IceBlue, 262, 286, 148, 34);
        btnModalCancel = MakePillBtn(T("Cancelar", "Cancel"), BtnSlate, TextSoft, 152, 286, 102, 34);

        btnModalOk.Click     += delegate { CloseInAppModal(); if (modalOkAct != null) modalOkAct(); };
        btnModalAlt.Click    += delegate { CloseInAppModal(); if (modalAltAct != null) modalAltAct(); };
        btnModalCancel.Click += delegate { CloseInAppModal(); if (modalCancelAct != null) modalCancelAct(); };

        pnlModalCard.Controls.AddRange(new Control[] { lblModalTitle, pnlModalBodyHost, btnModalCancel, btnModalAlt, btnModalOk });
        pnlModalOverlay.Controls.Add(pnlModalCard);
    }

    void PrepararFondoDifuminadoModal()
    {
        try
        {
            if (pnlMainHost == null || pnlMainHost.Width <= 4 || pnlMainHost.Height <= 4) return;
            pnlModalOverlay.Visible = false;
            int w = pnlMainHost.Width, h = pnlMainHost.Height;
            Bitmap blurred = null;
            using (var raw = new Bitmap(w, h))
            {
                pnlMainHost.DrawToBitmap(raw, new Rectangle(0, 0, w, h));
                int sw = Math.Max(1, w / 4);
                int sh = Math.Max(1, h / 4);
                using (var small = new Bitmap(sw, sh))
                {
                    using (var gs = Graphics.FromImage(small))
                    {
                        gs.InterpolationMode = InterpolationMode.Bilinear;
                        gs.DrawImage(raw, new Rectangle(0, 0, sw, sh));
                    }
                    blurred = new Bitmap(w, h);
                    using (var gf = Graphics.FromImage(blurred))
                    {
                        gf.InterpolationMode = InterpolationMode.Bilinear;
                        gf.DrawImage(small, new Rectangle(0, 0, w, h));
                        using (var scrim = new SolidBrush(Color.FromArgb(182, 8, 8, 12)))
                            gf.FillRectangle(scrim, 0, 0, w, h);
                    }
                }
            }
            var prev = pnlModalOverlay.BackgroundImage;
            pnlModalOverlay.BackgroundImage = blurred;
            pnlModalOverlay.BackgroundImageLayout = ImageLayout.None;
            if (prev != null) prev.Dispose();
        }
        catch { }
    }

    void ShowInAppModal(string title, string body, string okText, Action onOk, string altText, Action onAlt, string cancelText, Action onCancel)
    {
        lblModalTitle.Text = title;
        lblModalBody.Text = body ?? "";
        modalOkAct = onOk;
        modalAltAct = onAlt;
        modalCancelAct = onCancel;

        bool hasAlt = !string.IsNullOrEmpty(altText);
        bool hasCancel = !string.IsNullOrEmpty(cancelText);

        btnModalOk.Text = okText;
        btnModalOk.Visible = true;
        btnModalAlt.Text = altText ?? "";
        btnModalAlt.Visible = hasAlt;
        btnModalCancel.Text = cancelText ?? "";
        btnModalCancel.Visible = hasCancel;

        // Dynamic sizing: box adapts cleanly to text length so nothing ever gets cut off
        int hostW = Math.Max(420, pnlMainHost.Width);
        int hostH = Math.Max(320, pnlMainHost.Height);
        int maxCardW = Math.Min(640, hostW - 60);
        int minCardW = Math.Min(420, maxCardW);

        // Widen dynamically for multi-paragraph guides/confirmations so line wraps stay compact
        int prefW = (body != null && body.Length > 260) ? Math.Min(580, maxCardW) : Math.Min(480, maxCardW);
        int cardW = Math.Max(minCardW, prefW);

        // Account for all button widths even while pnlModalOverlay.Visible is still false
        int btnsW = Math.Max(92, TextRenderer.MeasureText(btnModalOk.Text, btnModalOk.Font).Width + 24) + 36;
        if (hasAlt) btnsW += Math.Max(96, TextRenderer.MeasureText(btnModalAlt.Text, btnModalAlt.Font).Width + 22) + 8;
        if (hasCancel) btnsW += Math.Max(84, TextRenderer.MeasureText(btnModalCancel.Text, btnModalCancel.Font).Width + 20) + 8;
        cardW = Math.Min(maxCardW, Math.Max(cardW, btnsW));

        int textW = cardW - 36;
        int exactTextH = 60;
        using (var g = CreateGraphics())
        {
            Size sz = TextRenderer.MeasureText(
                g, lblModalBody.Text, lblModalBody.Font,
                new Size(textW - 4, 2000),
                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            exactTextH = Math.Max(44, sz.Height + 16);
        }

        int maxBodyH = Math.Max(140, hostH - 130);
        bool needsScroll = exactTextH > maxBodyH;
        int bodyHostH = needsScroll ? maxBodyH : exactTextH;
        int lblW = needsScroll ? Math.Max(160, textW - SystemInformation.VerticalScrollBarWidth - 6) : textW;
        if (needsScroll)
        {
            using (var g = CreateGraphics())
            {
                Size sz = TextRenderer.MeasureText(
                    g, lblModalBody.Text, lblModalBody.Font,
                    new Size(lblW - 4, 4000),
                    TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                exactTextH = Math.Max(bodyHostH, sz.Height + 16);
            }
        }

        pnlModalOverlay.SuspendLayout();
        pnlModalCard.SuspendLayout();

        int cardH = bodyHostH + 98;
        int finalX = Math.Max(12, (hostW - cardW) / 2);
        int finalY = Math.Max(16, (hostH - cardH) / 2);
        pnlModalCard.SetBounds(finalX, finalY, cardW, cardH);
        lblModalTitle.SetBounds(18, 14, textW, 24);
        pnlModalBodyHost.AutoScroll = needsScroll;
        pnlModalBodyHost.SetBounds(18, 42, textW, bodyHostH);
        lblModalBody.SetBounds(0, 0, lblW, exactTextH);

        int bx = cardW - 18;
        int by = cardH - 42;
        btnModalOk.Width = Math.Max(92, TextRenderer.MeasureText(btnModalOk.Text, btnModalOk.Font).Width + 24);
        btnModalOk.Height = 30;
        bx -= btnModalOk.Width;
        btnModalOk.Location = new Point(bx, by);
        btnModalOk.BringToFront();
        if (hasAlt)
        {
            btnModalAlt.Width = Math.Max(96, TextRenderer.MeasureText(btnModalAlt.Text, btnModalAlt.Font).Width + 22);
            btnModalAlt.Height = 30;
            bx -= (btnModalAlt.Width + 8);
            btnModalAlt.Location = new Point(bx, by);
            btnModalAlt.BringToFront();
        }
        if (hasCancel)
        {
            btnModalCancel.Width = Math.Max(84, TextRenderer.MeasureText(btnModalCancel.Text, btnModalCancel.Font).Width + 20);
            btnModalCancel.Height = 30;
            bx -= (btnModalCancel.Width + 8);
            btnModalCancel.Location = new Point(bx, by);
            btnModalCancel.BringToFront();
        }

        pnlModalCard.ResumeLayout(true);
        pnlModalOverlay.SetBounds(0, 0, hostW, hostH);
        PrepararFondoDifuminadoModal();
        pnlModalOverlay.ResumeLayout(true);
        pnlModalOverlay.Visible = true;
        pnlModalOverlay.BringToFront();
        pnlModalOverlay.Update();
    }

    void ShowInAppNotice(string title, string body)
    {
        ShowInAppModal(title, body, T("Entendido", "Got it"), null, null, null, null, null);
    }

    void CloseInAppModal()
    {
        if (animControl == pnlModalCard && animTimer != null) animTimer.Stop();
        pnlModalOverlay.Visible = false;
        var prev = pnlModalOverlay.BackgroundImage;
        pnlModalOverlay.BackgroundImage = null;
        if (prev != null) prev.Dispose();
    }

    void MostrarInfoExtraDialog()
    {
        string body = esEspanol
            ? "1. Optimizar VRAM + RAM (botón naranja abajo)\n" +
              "Aligera Windows (tu cuenta HKCU), limpia RAM y cierra las apps marcadas.\n\n" +
              "2. Limpiar solo RAM\n" +
              "Libera memoria dormida al instante sin cerrar ningún programa.\n\n" +
              "3. Seleccionar automáticamente + Seguridad\n" +
              "Marca las apps que consumen VRAM (incluidos navegadores). Juegos y apps clave están protegidos, y antes de cerrar navegadores o apps grandes pide confirmación.\n\n" +
              "4. ¿Qué es HKCU?\n" +
              "Solo tu configuración visual de Windows. Restaurar lo devuelve todo en 1 clic."
            : "1. Optimize VRAM + RAM (bottom orange button)\n" +
              "Lightens Windows (HKCU), cleans RAM, and closes checked apps.\n\n" +
              "2. Clean RAM only\n" +
              "Frees dormant memory immediately without closing any app.\n\n" +
              "3. Auto-select & Safety\n" +
              "Selects real VRAM consumers (including browsers). Active games & key apps are protected, and browsers/heavy apps ask confirmation first.\n\n" +
              "4. What is HKCU?\n" +
              "Your personal Windows user settings only. Restore reverts all in 1 click.";

        ShowInAppNotice(T("Cómo funciona", "How it works"), body);
    }

    void ActualizarVistaSeguridad()
    {
        if (lblSecMeta4Val != null)
            lblSecMeta4Val.Text = exeSha256.Length > 14 ? exeSha256.Substring(0, 14) + "..." : exeSha256;
    }

    void SetBanner(string text, bool showDetail)
    {
        if (lblFooterStatus != null) lblFooterStatus.Text = text;
    }

    RoundBtn MakeChromeBtn(string text, Color hover, Color fg, string vectorGlyph)
    {
        return new RoundBtn
        {
            Text = text, Font = new Font(UiFont, 9.5f), Radius = 6, VectorGlyph = vectorGlyph,
            BgNormal = BgVoid, BgHover = hover, FgColor = fg, HasBorder = false,
            Size = new Size(34, 28), TabStop = false
        };
    }

    RoundBtn MakeTopNavBtn(string text, int tabIdx)
    {
        int w = Math.Max(72, TextRenderer.MeasureText(text, new Font(UiFont, 9.0f, FontStyle.Bold)).Width + 14);
        return new RoundBtn
        {
            Text = text, Font = new Font(UiFont, 9.0f, FontStyle.Bold), Radius = 8,
            BgNormal = BgVoid, BgHover = BgCardAlt, FgColor = TextSoft, HasBorder = false,
            Size = new Size(w, 30), Tag = tabIdx
        };
    }

    RoundBtn MakePillBtn(string texto, Color bg, Color fg, int x, int y, int w, int h)
    {
        return new RoundBtn
        {
            Text = texto, Font = new Font(UiFont, 8.25f, FontStyle.Bold), Radius = 8,
            BgNormal = bg, BgHover = ControlPaint.Light(bg, 0.14f), FgColor = fg,
            BorderColor = BorderCol, HasBorder = true,
            Location = new Point(x, y), Size = new Size(w, h)
        };
    }

    void DetenerMicroAnimacion()
    {
        if (animTimer != null) animTimer.Stop();
        if (animControl != null && !animControl.IsDisposed)
            animControl.Location = new Point(animBaseX, animBaseY);
        animControl = null;
    }

    void IniciarMicroAnimacion(Control ctrl, int targetX, int targetY, int offsetY)
    {
        if (ctrl == null || !IsHandleCreated) { if (ctrl != null) ctrl.Location = new Point(targetX, targetY); return; }
        DetenerMicroAnimacion();
        animControl = ctrl;
        animBaseX = targetX;
        animBaseY = targetY;
        animStep = 0;
        ctrl.Location = new Point(targetX, targetY + offsetY);

        if (animTimer == null)
        {
            animTimer = new System.Windows.Forms.Timer { Interval = 16 };
            animTimer.Tick += delegate
            {
                if (animControl == null || animControl.IsDisposed) { animTimer.Stop(); animControl = null; return; }
                animStep++;
                double t = (double)animStep / AnimStepsTotal;
                double ease = 1.0 - Math.Pow(1.0 - t, 3.0);
                int curY = animBaseY + (int)Math.Round(offsetY * (1.0 - ease));
                if (animStep >= AnimStepsTotal)
                {
                    animControl.Location = new Point(animBaseX, animBaseY);
                    animTimer.Stop();
                    animControl = null;
                }
                else
                {
                    animControl.Location = new Point(animBaseX, curY);
                }
            };
        }
        animTimer.Start();
    }

    void SwitchTab(int idx)
    {
        bool changed = (activeTab != idx);
        activeTab = idx;
        DetenerMicroAnimacion();
        CloseInAppModal();

        pnlMainHost.SuspendLayout();
        if (idx == 1) RecalcularTweaksDinamicos();
        if (idx == 2) ActualizarVistaSistema();
        if (idx == 3) ActualizarVistaSeguridad();

        pnlViewOpt.Visible    = (idx == 0);
        pnlViewTweaks.Visible = (idx == 1);
        pnlViewSys.Visible    = (idx == 2);
        pnlViewSec.Visible    = (idx == 3);
        pnlMainHost.ResumeLayout(true);

        RoundBtn[] navs = { navOpt, navTweaks, navSys, navSec };
        for (int i = 0; i < navs.Length; i++)
        {
            bool sel = (i == idx);
            navs[i].BgNormal = sel ? Ember : BgVoid;
            navs[i].BgHover  = sel ? EmberHover : BgCardAlt;
            navs[i].FgColor  = sel ? Color.FromArgb(14, 14, 16) : TextSoft;
            navs[i].Invalidate();
        }

        ActualizarTextosEstado();
        Panel activePanel = idx == 0 ? pnlViewOpt : (idx == 1 ? pnlViewTweaks : (idx == 2 ? pnlViewSys : pnlViewSec));
        if (changed) IniciarMicroAnimacion(activePanel, 18, 12, 8);
    }

    void SwitchTweaksSubTab(int sub)
    {
        bool changed = (tweaksSubTab != sub);
        tweaksSubTab = sub;
        UpdateTweakToolbar();
        ActualizarHeaderTweaks();
        ActualizarTitulosTweaks();
        ReconstruirTablaTweaks();
        ActualizarTextosEstado();
        if (changed) IniciarMicroAnimacion(pnlTweakTableCard, 0, 106, 7);
    }

    void UpdateTweakToolbar()
    {
        bool isWin = (tweaksSubTab == 0);
        subTabWin.FgColor         = isWin ? TextMain : TextMuted;
        subTabWin.UnderlineActive = isWin;
        subTabWin.Invalidate();
        subTabGame.FgColor         = !isWin ? TextMain : TextMuted;
        subTabGame.UnderlineActive = !isWin;
        subTabGame.Invalidate();

        btnTweakRescan.Visible   = isWin;
        btnTweakApplyAll.Visible = isWin;
        btnNewBackup.Visible     = isWin;
        lblHkcuMiniHint.Visible  = isWin;
    }

    void PaintTopBar(object sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var sep = new Pen(BorderCol, 1))
            g.DrawLine(sep, 0, pnlTopBar.Height - 1, pnlTopBar.Width, pnlTopBar.Height - 1);

        var rc = new Rectangle(18, 11, 34, 32);
        using (var p = MakeRoundPath(rc, 9))
        using (var bg = new LinearGradientBrush(rc, Color.FromArgb(38, 25, 29), Color.FromArgb(20, 25, 36), 135f))
        using (var borderBrush = new LinearGradientBrush(rc, EmberHover, IceBlue, 35f))
        using (var pen = new Pen(borderBrush, 1.7f))
        {
            g.FillPath(bg, p);
            g.DrawPath(pen, p);
        }

        // Centered compact geometric "Vr" monogram: bold orange V tucked neatly alongside electric-blue lowercase r
        using (var vPen = new Pen(EmberHover, 2.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        using (var rPen = new Pen(IceBlue, 2.3f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        {
            g.DrawLines(vPen, new[]
            {
                new PointF(25.5f, 20.5f),
                new PointF(30.2f, 33.5f),
                new PointF(34.9f, 20.5f)
            });
            g.DrawLine(rPen, 38.0f, 24.8f, 38.0f, 33.5f);
            g.DrawBezier(rPen, 38.0f, 27.6f, 38.7f, 24.5f, 41.6f, 24.4f, 43.6f, 25.5f);
        }
    }

    void PaintFooterBar(object sender, PaintEventArgs e)
    {
        using (var sep = new Pen(BorderCol, 1))
            e.Graphics.DrawLine(sep, 0, 0, pnlFooter.Width, 0);
    }

    void PaintVramMeter(object sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int w = pnlVramBar.Width, h = pnlVramBar.Height;
        var fullRc = new Rectangle(0, 0, w - 1, h - 1);
        using (var fullPath = MakeRoundPath(fullRc, h / 2))
        {
            using (var track = new SolidBrush(Color.FromArgb(30, 30, 38)))
                g.FillPath(track, fullPath);

            long pool = GetEffectiveVramPoolMb();
            if (pool > 0)
            {
                g.SetClip(fullPath);
                int x = 0;
                double allAppsMb = Math.Max(0, appsCloseableVramMb + protectedVramMb);
                int wWin  = (int)Math.Round(w * Math.Min(1.0, windowsVramMb / pool));
                int wApps = (int)Math.Round(w * Math.Min(1.0, allAppsMb / pool));

                if (wWin > 0) { using (var b = new SolidBrush(Ember)) g.FillRectangle(b, x, 0, Math.Min(w - x, wWin), h); x += wWin; }
                if (wApps > 0 && x < w) { using (var b = new SolidBrush(Amber)) g.FillRectangle(b, x, 0, Math.Min(w - x, wApps), h); }
                g.ResetClip();
            }
        }
    }

    void PaintRamMeter(object sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int w = pnlRamBar.Width, h = pnlRamBar.Height;
        var fullRc = new Rectangle(0, 0, w - 1, h - 1);
        using (var fullPath = MakeRoundPath(fullRc, h / 2))
        {
            using (var track = new SolidBrush(Color.FromArgb(30, 30, 38)))
                g.FillPath(track, fullPath);

            if (ramTotalGb > 0)
            {
                g.SetClip(fullPath);
                double activeGb = Math.Max(0, ramUsedGb);
                double cacheGb = Math.Max(0, Math.Min(ramCacheGb, Math.Max(0, ramTotalGb - activeGb)));
                int wActive = (int)Math.Round(w * Math.Min(1.0, activeGb / ramTotalGb));
                int wCache  = (int)Math.Round(w * Math.Min(1.0, cacheGb / ramTotalGb));

                if (wActive > 0) { using (var b = new SolidBrush(IceBlue)) g.FillRectangle(b, 0, 0, Math.Min(w, wActive), h); }
                if (wCache > 0 && wActive < w) { using (var b = new SolidBrush(Color.FromArgb(46, 178, 120))) g.FillRectangle(b, wActive, 0, Math.Min(w - wActive, wCache), h); }
                int usedAndCache = wActive + wCache;
                if (usedAndCache < w) { using (var b = new SolidBrush(Color.FromArgb(26, 98, 68))) g.FillRectangle(b, usedAndCache, 0, w - usedAndCache, h); }
                g.ResetClip();
            }
        }
    }

    void ToggleAppRowAt(int idx)
    {
        if (idx < 0 || idx >= lvApps.Items.Count) return;
        var row = lvApps.Items[idx].Tag as AppRow;
        if (row == null || row.IsProtected) return;
        if (checkedSet.Contains(row.Name)) checkedSet.Remove(row.Name);
        else checkedSet.Add(row.Name);
        lvApps.InvalidateRow(idx);
        ActualizarTextosEstado();
    }

    void SelectTweakRowAt(int idx)
    {
        if (idx < 0 || idx >= lvTweaks.Items.Count) return;
        var tw = lvTweaks.Items[idx].Tag as TweakEntry;
        if (tw == null) return;
        if (tweaksSubTab == 0) selectedWinKey = tw.Key;
        else selectedGameKey = tw.Key;
        for (int i = 0; i < lvTweaks.Items.Count; i++)
            lvTweaks.Items[i].Selected = (i == idx);
        lvTweaks.Invalidate();
        ActualizarInspectorTweak();
    }

    void OnAppsColumnClick(int col)
    {
        if (col == sortCol) sortDesc = !sortDesc;
        else { sortCol = col; sortDesc = (col == 1 || col == 2 || col == 4); }
        ActualizarTitulosColumnas();
        ReconstruirListaFiltrada(true);
    }

    void OnTweaksColumnClick(int col)
    {
        if (col <= 0) return;
        if (col == tweakSortCol) tweakSortDesc = !tweakSortDesc;
        else { tweakSortCol = col; tweakSortDesc = (col == 3 || col == 4); }
        ActualizarTitulosTweaks();
        ReconstruirTablaTweaks();
    }

    void ActualizarTitulosColumnas()
    {
        lvApps.SortCol = sortCol;
        lvApps.SortDesc = sortDesc;
        for (int i = 0; i < lvApps.Columns.Count; i++)
            lvApps.Columns[i].Text = colBaseTitles[i];
        lvApps.Invalidate();
    }

    void ActualizarTitulosTweaks()
    {
        string[] baseCols = tweaksSubTab == 0
            ? new[] { "#", T("Ajuste de Windows (tu cuenta)", "Windows Setting (your user)"), T("Estado", "Status"), T("Nota", "Score"), T("Ahorro est.", "Est. Savings") }
            : new[] { "#", T("Ajuste gráfico en juegos", "In-Game Setting"), T("Prioridad", "Priority"), T("Nota", "Score"), T("Ahorro est.", "Est. Savings") };
        lvTweaks.SortCol = tweakSortCol;
        lvTweaks.SortDesc = tweakSortDesc;
        for (int i = 0; i < lvTweaks.Columns.Count; i++)
            lvTweaks.Columns[i].Text = baseCols[i];
        lvTweaks.Invalidate();
    }

    int CompararFilas(AppRow a, AppRow b)
    {
        int cmp = 0;
        switch (sortCol)
        {
            case 0: cmp = string.Compare(a.Display, b.Display, StringComparison.CurrentCultureIgnoreCase); break;
            case 1: cmp = a.VramMb.CompareTo(b.VramMb); if (cmp == 0) cmp = a.RamMb.CompareTo(b.RamMb); break;
            case 2: cmp = a.RamMb.CompareTo(b.RamMb); if (cmp == 0) cmp = a.VramMb.CompareTo(b.VramMb); break;
            case 3: cmp = string.Compare(a.StatusText, b.StatusText, StringComparison.CurrentCultureIgnoreCase); break;
            case 4: cmp = a.Count.CompareTo(b.Count); if (cmp == 0) cmp = a.VramMb.CompareTo(b.VramMb); break;
        }
        if (cmp == 0) cmp = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
        return sortDesc ? -cmp : cmp;
    }

    void Colocar()
    {
        DetenerMicroAnimacion();
        int w = ClientSize.Width;
        int h = ClientSize.Height;

        pnlTopBar.SuspendLayout();
        pnlMainHost.SuspendLayout();

        // Top Bar (VODKA style)
        pnlTopBar.SetBounds(0, 0, w, 54);
        int nx = lblTitleBarText.Right + 10;
        navOpt.Location    = new Point(nx, 12);
        navTweaks.Location = new Point(navOpt.Right + 3, 12);
        navSys.Location    = new Point(navTweaks.Right + 3, 12);
        navSec.Location    = new Point(navSys.Right + 3, 12);

        btnWinClose.Location = new Point(w - 42, 13);
        btnWinMax.Location   = new Point(w - 78, 13);
        btnWinMin.Location   = new Point(w - 114, 13);
        pnlTopStatusPill.Location = new Point(Math.Max(navSec.Right + 64, w - 124 - pnlTopStatusPill.Width), 13);
        btnLangGlobe.Location = new Point(pnlTopStatusPill.Left - btnLangGlobe.Width - 6, 13);

        // Footer Bar (VODKA style)
        pnlFooter.SetBounds(0, h - 54, w, 54);
        btnOptimizar.Location = new Point(w - btnOptimizar.Width - 18, 9);
        int footRight = btnOptimizar.Visible ? btnOptimizar.Left : (w - 18);
        lblFooterStatus.SetBounds(250, 17, Math.Max(140, footRight - 268), 20);

        // Main Host
        int mainH = h - 108;
        pnlMainHost.SetBounds(0, 54, w, mainH);

        int pad = 18;
        int innerW = w - (pad * 2);
        int viewH = Math.Max(220, mainH - 24);
        pnlViewOpt.SetBounds(pad, 12, innerW, viewH);
        pnlViewTweaks.SetBounds(pad, 12, innerW, viewH);
        pnlViewSys.SetBounds(pad, 12, innerW, viewH);
        pnlViewSec.SetBounds(pad, 12, innerW, viewH);

        // Optimizador 2-column grid
        int rightColW = Math.Min(356, Math.Max(316, (int)(innerW * 0.35)));
        int leftColW  = innerW - rightColW - 14;

        pnlLeftAppsCard.SetBounds(0, 0, leftColW, viewH);
        lblAppsCardSub.Width = leftColW - 32;
        btnRefrescar.Location = new Point(leftColW - 44, 60);
        int srchX = btnExtraInfo.Right + 8;
        int srchW = Math.Max(78, btnRefrescar.Left - srchX - 6);
        pnlSearchBox.SetBounds(srchX, 60, srchW, 28);
        txtFilter.Size = new Size(Math.Max(54, srchW - 18), 18);

        lvApps.SetBounds(12, 96, leftColW - 24, Math.Max(140, viewH - 108));
        AjustarColumnasApps();

        int rx = leftColW + 14;
        int teleH = 172;
        pnlCardTelemetry.SetBounds(rx, 0, rightColW, teleH);
        lblGpuTotalInfo.SetBounds(rightColW - 216, 14, 200, 18);
        pnlVramBar.SetBounds(16, 36, rightColW - 32, 9);
        lblWinVramPill.SetBounds(16, 50, rightColW - 32, 17);
        lblVramLegend.SetBounds(16, 68, rightColW - 32, 16);
        lblRamPc.SetBounds(rightColW - 216, 92, 200, 18);
        pnlRamBar.SetBounds(16, 114, rightColW - 32, 9);
        lblRamSub.SetBounds(16, 128, rightColW - 32, 17);
        lblRamLegend.SetBounds(16, 146, rightColW - 32, 16);

        int actH = 216;
        pnlCardActions.SetBounds(rx, teleH + 10, rightColW, actH);
        btnLimpiarRam.Width = rightColW - 32;
        btnRestaurar.Width  = rightColW - 32;
        pnlActionSep.Width  = rightColW - 32;
        chkDeepRam.Location = new Point(rightColW - 56, 134);
        chkForzarWindows.Location = new Point(rightColW - 56, 176);
        lblToggleDeepSub.Width  = rightColW - 84;
        lblToggleForceSub.Width = rightColW - 84;

        int conY = teleH + 10 + actH + 10;
        pnlCardConsole.SetBounds(rx, conY, rightColW, Math.Max(90, viewH - conY));
        txtLiveConsole.SetBounds(12, 30, rightColW - 24, Math.Max(50, pnlCardConsole.Height - 40));

        // Tweaks view layout
        pnlTweakHeader.SetBounds(0, 0, innerW, 96);
        btnNewBackup.Location     = new Point(innerW - 124, 11);
        btnTweakApplyAll.Location = new Point(btnNewBackup.Left - 114, 11);
        btnTweakRescan.Location   = new Point(btnTweakApplyAll.Left - 98, 11);
        lblHkcuMiniHint.Location  = new Point(Math.Max(420, innerW - lblHkcuMiniHint.Width - 16), 70);
        lblTweakGpuBadge.Width    = Math.Max(220, lblHkcuMiniHint.Left - 28);

        int detailH = 166;
        int tableH = Math.Max(180, viewH - 96 - detailH - 20);
        pnlTweakTableCard.SetBounds(0, 106, innerW, tableH);
        lvTweaks.SetBounds(12, 10, innerW - 24, Math.Max(140, tableH - 20));
        AjustarColumnasTweaks();

        pnlTweakDetailCard.SetBounds(0, pnlTweakTableCard.Bottom + 10, innerW, detailH);
        lblDetailTitle.Width = Math.Max(240, innerW - 260);
        btnDetailRevert.Location = new Point(innerW - 120, 10);
        btnDetailApply.Location  = new Point(innerW - 230, 10);
        btnDetailUri.Location    = new Point(innerW - 156, 10);
        lblDetailBadges.Width  = innerW - 32;
        lblDetailWhy.Width     = innerW - 32;
        lblDetailPros.Width    = innerW - 32;
        lblDetailContras.Width = innerW - 32;
        AjustarTextoInspectorTweak();

        // Security view layout
        int secRightW = Math.Min(320, Math.Max(270, (int)(innerW * 0.34)));
        int secLeftW  = innerW - secRightW - 14;
        pnlSecChecksCard.SetBounds(0, 126, secLeftW, Math.Max(260, viewH - 126));
        foreach (Control sc in pnlSecChecksCard.Controls)
        {
            if (object.Equals(sc.Tag, "sec_desc")) sc.Width = Math.Max(200, secLeftW - 68);
            else if (object.Equals(sc.Tag, "sec_sep")) sc.Width = Math.Max(220, secLeftW - 32);
        }
        pnlSecRightCard.SetBounds(secLeftW + 14, 126, secRightW, Math.Max(220, viewH - 126));
        btnOpenFolder.Width  = secRightW - 32;
        btnCopySha.Width     = secRightW - 32;
        btnViewLicense.Width = secRightW - 32;

        ColocarVistaSistema(innerW, viewH);

        if (pnlModalOverlay.Visible)
        {
            pnlModalOverlay.SetBounds(0, 0, pnlMainHost.Width, pnlMainHost.Height);
            pnlModalCard.Location = new Point(Math.Max(12, (pnlModalOverlay.Width - pnlModalCard.Width) / 2), Math.Max(16, (pnlModalOverlay.Height - pnlModalCard.Height) / 2));
        }

        pnlMainHost.ResumeLayout(true);
        pnlTopBar.ResumeLayout(true);
    }

    void AjustarColumnasApps()
    {
        if (lvApps == null || lvApps.Columns.Count < 5) return;
        int procW = 92;
        try
        {
            using (var hf = new Font(UiFont, 8f, FontStyle.Bold))
                procW = Math.Max(92, TextRenderer.MeasureText("▼ " + colBaseTitles[4], hf).Width + 16);
        }
        catch { }
        lvApps.Columns[1].Width = 84;
        lvApps.Columns[2].Width = 78;
        lvApps.Columns[3].Width = 136;
        lvApps.Columns[4].Width = procW;
        lvApps.UpdateFlexColumnWidth();
    }

    void AjustarColumnasTweaks()
    {
        if (lvTweaks == null || lvTweaks.Columns.Count < 5) return;
        lvTweaks.Columns[0].Width = 44;
        lvTweaks.Columns[2].Width = 126;
        lvTweaks.Columns[3].Width = 68;
        lvTweaks.Columns[4].Width = 168;
        lvTweaks.UpdateFlexColumnWidth();
    }

    // --- Universal GPU & Memory-Type Detection (NVIDIA, AMD, Intel, dGPU + iGPU/APU) ---
    void DetectarGpuHardware()
    {
        allGpus.Clear();
        try
        {
            Guid iidFactory = new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
            IntPtr factory;
            if (CreateDXGIFactory1(ref iidFactory, out factory) == 0)
            {
                try
                {
                    IntPtr vtable = Marshal.ReadIntPtr(factory);
                    var enumAdapters = (EnumAdapters1Del)Marshal.GetDelegateForFunctionPointer(
                        Marshal.ReadIntPtr(vtable, 12 * IntPtr.Size), typeof(EnumAdapters1Del));
                    var seenLuids = new HashSet<long>();
                    var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    for (uint i = 0; ; i++)
                    {
                        IntPtr adp;
                        if (enumAdapters(factory, i, out adp) != 0) break;
                        try
                        {
                            IntPtr avt = Marshal.ReadIntPtr(adp);
                            var getDesc1 = (GetDesc1Del)Marshal.GetDelegateForFunctionPointer(
                                Marshal.ReadIntPtr(avt, 10 * IntPtr.Size), typeof(GetDesc1Del));
                            DXGI_ADAPTER_DESC1 d;
                            if (getDesc1(adp, out d) == 0 && (d.Flags & 2u) == 0)
                            {
                                long dedMb = (long)((ulong)d.DedicatedVideoMemory / 1048576UL);
                                long shMb  = (long)((ulong)d.SharedSystemMemory / 1048576UL);
                                if (dedMb == 0 && shMb == 0) continue;
                                if (d.VendorId != 0x10DE && d.VendorId != 0x1002 && d.VendorId != 0x8086 && dedMb == 0) continue;
                                string gName = (d.Description ?? "").Trim();
                                if (!seenLuids.Add(d.AdapterLuid) || !seenNames.Add(gName + "|" + dedMb)) continue;

                                int high = (int)(d.AdapterLuid >> 32);
                                uint low = (uint)(d.AdapterLuid & 0xFFFFFFFFL);
                                string vendor = d.VendorId == 0x10DE ? "NVIDIA" : (d.VendorId == 0x1002 ? "AMD" : (d.VendorId == 0x8086 ? "Intel" : "GPU"));
                                bool isInt = dedMb < 1024 && shMb > dedMb;
                                allGpus.Add(new GpuInfo
                                {
                                    Name = gName,
                                    Vendor = vendor,
                                    DedicatedMb = dedMb,
                                    SharedMb = shMb,
                                    LuidTag = string.Format("luid_0x{0:X8}_0x{1:X8}", high, low),
                                    IsIntegrated = isInt
                                });
                            }
                        }
                        finally { Marshal.Release(adp); }
                    }
                }
                finally { Marshal.Release(factory); }
            }
        }
        catch { }

        if (allGpus.Count > 0)
        {
            GpuInfo best = allGpus[0];
            for (int i = 1; i < allGpus.Count; i++)
            {
                long bScore = best.DedicatedMb >= 1024 ? best.DedicatedMb : (best.DedicatedMb + best.SharedMb / 4);
                long cScore = allGpus[i].DedicatedMb >= 1024 ? allGpus[i].DedicatedMb : (allGpus[i].DedicatedMb + allGpus[i].SharedMb / 4);
                if (cScore > bScore) best = allGpus[i];
            }
            gpuNombre = best.Name;
            gpuVendor = best.Vendor;
            gpuLuidTag = best.LuidTag;
            gpuTotalMb = best.DedicatedMb;
            gpuSharedMb = best.SharedMb;
            gpuIsIntegrated = best.IsIntegrated;
            gpuMemoryTypeLabel = gpuIsIntegrated
                ? T("Unificada/APU", "Unified/APU")
                : T("Dedicada", "Dedicated");
            return;
        }

        try
        {
            using (var baseKey = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}"))
            {
                if (baseKey == null) return;
                long bestMb = 0;
                string bestName = null;
                foreach (string sub in baseKey.GetSubKeyNames())
                {
                    if (!sub.StartsWith("0")) continue;
                    using (var sk = baseKey.OpenSubKey(sub))
                    {
                        if (sk == null) continue;
                        object qmem = sk.GetValue("HardwareInformation.qwMemorySize");
                        object dmem = sk.GetValue("HardwareInformation.MemorySize");
                        long mb = 0;
                        if (qmem is long) mb = ((long)qmem) / 1048576L;
                        else if (qmem is byte[] && ((byte[])qmem).Length == 8) mb = BitConverter.ToInt64((byte[])qmem, 0) / 1048576L;
                        else if (dmem is int) mb = ((uint)(int)dmem) / 1048576L;

                        object desc = sk.GetValue("DriverDesc");
                        if (mb > bestMb && desc != null) { bestMb = mb; bestName = desc.ToString(); }
                    }
                }
                if (bestName != null)
                {
                    gpuNombre = bestName;
                    gpuTotalMb = bestMb;
                    gpuIsIntegrated = bestMb < 1024;
                    gpuMemoryTypeLabel = gpuIsIntegrated ? T("Unificada/APU", "Unified/APU") : T("Dedicada", "Dedicated");
                }
            }
        }
        catch { }
    }

    string DetectarTipoMemoriaWmi()
    {
        try
        {
            var searcher = new ManagementObjectSearcher("SELECT Name, VideoMemoryType FROM Win32_VideoController");
            foreach (ManagementObject obj in searcher.Get())
            {
                string n = obj["Name"] != null ? obj["Name"].ToString() : "";
                if (!string.IsNullOrEmpty(gpuNombre) && n.IndexOf(gpuNombre, StringComparison.OrdinalIgnoreCase) < 0 && allGpus.Count > 1)
                    continue;
                int vmt = obj["VideoMemoryType"] != null ? Convert.ToInt32(obj["VideoMemoryType"]) : 0;
                switch (vmt)
                {
                    case 3: return "VRAM";
                    case 4: return "DRAM";
                    case 5: return "SRAM";
                    case 6: return "WRAM";
                    case 12: return "SDRAM";
                    case 13: return "SGRAM";
                }
            }
        }
        catch { }
        return gpuMemoryTypeLabel;
    }

    long GetEffectiveVramPoolMb()
    {
        if (!gpuIsIntegrated && gpuTotalMb >= 512) return gpuTotalMb;
        return Math.Max(gpuTotalMb, gpuTotalMb + gpuSharedMb);
    }

    void QueryDxgiLiveBudget(out long budgetMb, out long usageMb)
    {
        budgetMb = 0;
        usageMb = 0;
        try
        {
            Guid iidFactory = new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
            Guid iidAdp3 = new Guid("645967a4-1392-4310-a798-8053ce3e93fd");
            IntPtr factory;
            if (CreateDXGIFactory1(ref iidFactory, out factory) == 0)
            {
                try
                {
                    IntPtr vtable = Marshal.ReadIntPtr(factory);
                    var enumAdapters = (EnumAdapters1Del)Marshal.GetDelegateForFunctionPointer(
                        Marshal.ReadIntPtr(vtable, 12 * IntPtr.Size), typeof(EnumAdapters1Del));
                    long bestScore = -1;
                    for (uint i = 0; ; i++)
                    {
                        IntPtr adp;
                        if (enumAdapters(factory, i, out adp) != 0) break;
                        try
                        {
                            IntPtr avt = Marshal.ReadIntPtr(adp);
                            var getDesc1 = (GetDesc1Del)Marshal.GetDelegateForFunctionPointer(
                                Marshal.ReadIntPtr(avt, 10 * IntPtr.Size), typeof(GetDesc1Del));
                            DXGI_ADAPTER_DESC1 d;
                            if (getDesc1(adp, out d) == 0 && (d.Flags & 2u) == 0)
                            {
                                long dedMb = (long)((ulong)d.DedicatedVideoMemory / 1048576UL);
                                long shMb  = (long)((ulong)d.SharedSystemMemory / 1048576UL);
                                if (dedMb == 0 && shMb == 0) continue;
                                long score = dedMb >= 1024 ? dedMb : (dedMb + shMb / 4);
                                if (score > bestScore)
                                {
                                    var qi = (QueryInterfaceDel)Marshal.GetDelegateForFunctionPointer(
                                        Marshal.ReadIntPtr(avt, 0), typeof(QueryInterfaceDel));
                                    IntPtr adp3;
                                    if (qi(adp, ref iidAdp3, out adp3) == 0)
                                    {
                                        try
                                        {
                                            IntPtr a3vt = Marshal.ReadIntPtr(adp3);
                                            var qvmi = (QueryVideoMemoryInfoDel)Marshal.GetDelegateForFunctionPointer(
                                                Marshal.ReadIntPtr(a3vt, 14 * IntPtr.Size), typeof(QueryVideoMemoryInfoDel));
                                            DXGI_QUERY_VIDEO_MEMORY_INFO memInfo;
                                            int seg = dedMb >= 512 ? 0 : 1;
                                            if (qvmi(adp3, 0, seg, out memInfo) == 0)
                                            {
                                                bestScore = score;
                                                budgetMb = (long)(memInfo.Budget / 1048576UL);
                                                usageMb  = (long)(memInfo.CurrentUsage / 1048576UL);
                                            }
                                        }
                                        finally { Marshal.Release(adp3); }
                                    }
                                }
                            }
                        }
                        finally { Marshal.Release(adp); }
                    }
                }
                finally { Marshal.Release(factory); }
            }
        }
        catch { }
    }

    static void CalcReserveAndBudget(long totalMb, int fragPct, int capPct, out long reserveMb, out long budgetMb)
    {
        long fMb = Math.Min(512L, (long)Math.Round((totalMb * (double)fragPct) / 100.0));
        long cMb = Math.Min(256L, (long)Math.Round((totalMb * (double)capPct)  / 100.0));
        reserveMb = fMb + cMb;
        budgetMb  = Math.Max(0L, totalMb - reserveMb);
    }

    VramReserveProfile CalcularPerfilReservaVram()
    {
        long totalMb = gpuTotalMb > 0 ? gpuTotalMb : GetEffectiveVramPoolMb();
        if (totalMb <= 0) totalMb = 4096;

        long defFragMb = Math.Min(512L, (long)Math.Round(totalMb * 0.10));
        long defCapMb  = Math.Min(256L, (long)Math.Round(totalMb * 0.05));
        long defResMb  = defFragMb + defCapMb;
        long defBudMb  = Math.Max(1L, totalMb - defResMb);

        var prof = new VramReserveProfile
        {
            TotalMb = totalMb,
            IsIntegrated = gpuIsIntegrated,
            DefaultReserveMb = defResMb,
            DefaultBudgetMb = defBudMb
        };

        if (gpuIsIntegrated)
        {
            prof.TierName = T("iGPU / APU (Memoria unificada)", "iGPU / APU (Unified memory)");
            prof.MinSafeReserveMb = 200;
            prof.ImpactNote = T(
                "Tu GPU integrada comparte RAM del sistema como VRAM. Este ajuste está pensado para gráficas con VRAM dedicada (2–16+ GB); en iGPU/APU el impacto suele ser mínimo.",
                "Your integrated GPU shares system RAM as VRAM. This tune mainly helps dedicated VRAM GPUs (2–16+ GB); on iGPU/APU the effect is usually minimal.");
        }
        else if (totalMb <= 2600)
        {
            prof.TierName = T("2 GB (Muy ajustada)", "2 GB (Tight)");
            prof.MinSafeReserveMb = 200;
            prof.ImpactNote = T(
                "Impacto MUY ALTO: en 2 GB cada megabyte cuenta. Liberar memoria reservada puede subir tu presupuesto DXGI útil hasta un ~10%–14%.\nNota de escala: a mayor VRAM (12–16+ GB), este mismo ahorro de ~300–500 MB es un % mucho menor y apenas se nota.",
                "VERY HIGH impact: at 2 GB every MB matters. Reclaiming reserve can boost usable DXGI budget by ~10%–14%.\nScale note: on larger GPUs (12–16+ GB), the same ~300–500 MB is a tiny % and barely noticeable.");
        }
        else if (totalMb <= 4700)
        {
            prof.TierName = T("4 GB (Ajustada)", "4 GB (Tight)");
            prof.MinSafeReserveMb = 235;
            prof.ImpactNote = T(
                "Impacto ALTO: en gráficas de 4 GB liberar ~250–385 MB supone un +7% a +11% real de VRAM útil, evitando cortes bruscos de texturas.\nNota de escala: Windows limita su reserva a 768 MB máx. (512+256 MB), así que en gráficas de 12–16+ GB este ahorro (~2%–3%) se nota mucho menos.",
                "HIGH impact: on 4 GB cards, freeing ~250–385 MB adds +7% to +11% real usable VRAM and prevents sudden texture drops.\nScale note: Windows caps its reserve at 768 MB max (512+256 MB), so on 12–16+ GB cards this gain (~2%–3%) matters far less.");
        }
        else if (totalMb <= 6800)
        {
            prof.TierName = T("6 GB (Media-ajustada)", "6 GB (Mid-tight)");
            prof.MinSafeReserveMb = 235;
            prof.ImpactNote = T(
                "Impacto NOTABLE: en 6 GB (~768 MB reservados de fábrica), liberar ~340–530 MB da un +6% a +10% extra de presupuesto útil en juegos exigentes.\nNota de escala: como Windows topa la reserva en 768 MB, en gráficas de 12–16+ GB ahorrar 400–500 MB supone solo ~2%–3% y se nota mucho menos.",
                "NOTICEABLE impact: on 6 GB (~768 MB factory reserve), freeing ~340–530 MB adds +6% to +10% usable budget in demanding games.\nScale note: since Windows caps reserve at 768 MB, on 12–16+ GB cards saving 400–500 MB is only ~2%–3% and much less noticeable.");
        }
        else if (totalMb <= 9200)
        {
            prof.TierName = T("8 GB (Estándar)", "8 GB (Standard)");
            prof.MinSafeReserveMb = 260;
            prof.ImpactNote = T(
                "Impacto MODERADO: en 8 GB liberar ~300–500 MB supone un +4% a +7% de presupuesto extra. Útil si vas justo con Ray Tracing o mods.\nNota de escala: a mayor VRAM (12–16+ GB), los ~300–500 MB ahorrados representan un % aún menor porque ya suele sobrar memoria.",
                "MODERATE impact: on 8 GB, freeing ~300–500 MB adds +4% to +7% budget headroom. Helpful when near the limit with RT or mods.\nScale note: with higher VRAM (12–16+ GB), saving ~300–500 MB is a smaller % and matters even less.");
        }
        else
        {
            prof.TierName = T("12+ GB (Sobrada)", "12+ GB (Plentiful)");
            prof.MinSafeReserveMb = 300;
            prof.ImpactNote = T(
                "Impacto MENOR: tu GPU ya tiene mucha VRAM y Windows limita su reserva fija a 768 MB máx. (512+256 MB).\nLiberar ~300–470 MB aquí solo representa ~2%–3% extra y apenas se nota en rendimiento frente a tarjetas de 4–6 GB, donde esos mismos MB marcan una gran diferencia.",
                "LOW impact: your GPU already has plenty of VRAM and Windows caps its fixed reserve at 768 MB max (512+256 MB).\nFreeing ~300–470 MB here is only ~2%–3% extra and barely noticeable compared to 4–6 GB GPUs where those MB make a huge difference.");
        }

        int[] ids = { 0, 1, 2, 3 };
        double[] reds = { 0.0, 0.25, 0.50, 0.70 };
        string[] namesEs = { "Fábrica Windows", "Conservador (-25%)", "Equilibrado (-50%)", "Agresivo (-70%)" };
        string[] namesEn = { "Windows Default", "Conservative (-25%)", "Balanced (-50%)", "Aggressive (-70%)" };
        string[] tagsEs  = { "Original", "Muy estable", "Recomendado", "Límite prueba" };
        string[] tagsEn  = { "Original", "Very stable", "Recommended", "Limit test" };

        for (int i = 0; i < ids.Length; i++)
        {
            if (ids[i] == 0)
            {
                prof.Levels.Add(new VramReserveLevel
                {
                    Id = 0, Title = esEspanol ? namesEs[0] : namesEn[0], ShortTag = esEspanol ? tagsEs[0] : tagsEn[0],
                    FragPct = null, CapPct = null, FragDisp = 10, CapDisp = 5,
                    ReserveMb = defResMb, BudgetMb = defBudMb, GainMb = 0, GainPct = 0.0
                });
            }
            else
            {
                double wantFrag = defFragMb * (1.0 - reds[i]);
                double wantCap  = defCapMb  * (1.0 - reds[i]);
                double sum = wantFrag + wantCap;
                if (sum > 0 && sum < prof.MinSafeReserveMb)
                {
                    double sc = prof.MinSafeReserveMb / sum;
                    wantFrag = Math.Min(defFragMb, wantFrag * sc);
                    wantCap  = Math.Min(defCapMb,  wantCap  * sc);
                }
                int fPct = Math.Max(1, Math.Min(10, (int)Math.Round((wantFrag * 100.0) / totalMb)));
                int cPct = Math.Max(1, Math.Min(5,  (int)Math.Round((wantCap  * 100.0) / totalMb)));
                long rMb, bMb;
                CalcReserveAndBudget(totalMb, fPct, cPct, out rMb, out bMb);
                long gMb = bMb - defBudMb;
                double gPct = defBudMb > 0 ? ((double)gMb * 100.0) / defBudMb : 0.0;
                prof.Levels.Add(new VramReserveLevel
                {
                    Id = ids[i], Title = esEspanol ? namesEs[i] : namesEn[i], ShortTag = esEspanol ? tagsEs[i] : tagsEn[i],
                    FragPct = fPct, CapPct = cPct, FragDisp = fPct, CapDisp = cPct,
                    ReserveMb = rMb, BudgetMb = bMb, GainMb = gMb, GainPct = gPct
                });
            }
        }
        return prof;
    }

    static void ReadVramReserveRegistry(out int? fragPct, out int? capPct)
    {
        fragPct = null;
        capPct = null;
        try
        {
            using (var rk = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\GraphicsDrivers\MemoryManager"))
            {
                if (rk != null)
                {
                    object f = rk.GetValue("VideoMemoryFragmentationBuffer");
                    object c = rk.GetValue("ProcessBudgetCapBuffer");
                    if (f is int) fragPct = (int)f;
                    if (c is int) capPct  = (int)c;
                }
            }
        }
        catch { }
    }

    void PaintDxgiLiveMeter(object sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int w = pnlDxgiLiveBar.Width, h = pnlDxgiLiveBar.Height;
        if (w <= 4 || h <= 2) return;
        var fullRc = new Rectangle(0, 0, w - 1, h - 1);
        using (var fullPath = MakeRoundPath(fullRc, h / 2))
        {
            using (var track = new SolidBrush(Color.FromArgb(30, 30, 38)))
                g.FillPath(track, fullPath);
            long total = gpuTotalMb > 0 ? gpuTotalMb : GetEffectiveVramPoolMb();
            if (total > 0 && dxgiLiveBudgetMb > 0)
            {
                g.SetClip(fullPath);
                int wBud = (int)Math.Round(w * Math.Min(1.0, (double)dxgiLiveBudgetMb / total));
                int wUse = (int)Math.Round(w * Math.Min(1.0, (double)dxgiLiveUsageMb  / total));
                if (wBud > 0) { using (var b = new SolidBrush(Color.FromArgb(46, 178, 120))) g.FillRectangle(b, 0, 0, Math.Min(w, wBud), h); }
                if (wUse > 0) { using (var b = new SolidBrush(Ember)) g.FillRectangle(b, 0, 0, Math.Min(wBud, wUse), h); }
                g.ResetClip();
            }
        }
    }

    void ActualizarPanelReservaVram()
    {
        if (lblVramGpuHead == null) return;
        QueryDxgiLiveBudget(out dxgiLiveBudgetMb, out dxgiLiveUsageMb);
        var prof = CalcularPerfilReservaVram();

        lblVramGpuHead.Text = string.Format("{0} · {1:N0} MB ({2})", gpuNombre, prof.TotalMb, prof.TierName);
        if (dxgiLiveBudgetMb > 0)
        {
            double budPct = prof.TotalMb > 0 ? (dxgiLiveBudgetMb * 100.0 / prof.TotalMb) : 0.0;
            lblVramDxgiText.Text = string.Format(
                T("Presupuesto DXGI en vivo: {0:N0} MB de {1:N0} MB ({2:0.0}%)",
                  "Live DXGI budget: {0:N0} MB of {1:N0} MB ({2:0.0}%)"),
                dxgiLiveBudgetMb, prof.TotalMb, budPct);
            lblVramDxgiText.ForeColor = Emerald;
            lblVramDxgiSub.Text = string.Format(
                T("En uso ahora: {0:N0} MB · Reserva actual de Windows + otros procesos: {1:N0} MB",
                  "In use now: {0:N0} MB · Windows reserve + other apps right now: {1:N0} MB"),
                dxgiLiveUsageMb, Math.Max(0, prof.TotalMb - dxgiLiveBudgetMb));
        }
        else
        {
            lblVramDxgiText.Text = T("Presupuesto DXGI en vivo no disponible en este adaptador.", "Live DXGI budget unavailable on this adapter.");
            lblVramDxgiText.ForeColor = TextSoft;
            lblVramDxgiSub.Text = "";
        }

        int? curF, curC;
        ReadVramReserveRegistry(out curF, out curC);
        if (!curF.HasValue && !curC.HasValue)
        {
            lblVramRegText.Text = T("Registro Windows: Fábrica (10% / 5% · sin cambios)", "Windows Registry: Default (10% / 5% · untouched)");
            lblVramRegText.ForeColor = TextSoft;
        }
        else
        {
            int fVal = curF ?? 10;
            int cVal = curC ?? 5;
            long estRes, estBud;
            CalcReserveAndBudget(prof.TotalMb, fVal, cVal, out estRes, out estBud);
            long gainMb = estBud - prof.DefaultBudgetMb;
            double gainPct = prof.DefaultBudgetMb > 0 ? (gainMb * 100.0 / prof.DefaultBudgetMb) : 0.0;
            lblVramRegText.Text = string.Format(
                T("Registro Windows: Activo {0}% / {1}% (est. ~{2:N0} MB · +{3:N0} MB / +{4:0.0}%)",
                  "Windows Registry: Active {0}% / {1}% (est. ~{2:N0} MB · +{3:N0} MB / +{4:0.0}%)"),
                fVal, cVal, estBud, gainMb, gainPct);
            lblVramRegText.ForeColor = IceBlue;
        }

        lblVramImpactNote.Text = prof.ImpactNote;

        RoundBtn[] lvlBtns = { btnVramLvl1, btnVramLvl2, btnVramLvl3 };
        for (int i = 0; i < 3; i++)
        {
            var lv = prof.Levels[i + 1];
            bool active = curF.HasValue && curC.HasValue && curF.Value == lv.FragDisp && curC.Value == lv.CapDisp;
            string mark = active ? "✓ " : "";
            lvlBtns[i].Text = string.Format(
                "{0}[{1}] {2}  ->  +{3:N0} MB (+{4:0.0}%)  [{5}%/{6}% · {7}]",
                mark, lv.Id, lv.Title, lv.GainMb, lv.GainPct, lv.FragDisp, lv.CapDisp, lv.ShortTag);
        }
        btnVramReset.Enabled = curF.HasValue || curC.HasValue;

        if (vramNeedRebootBanner)
        {
            lblVramActionNote.Text = T(
                "⚠ Cambio guardado en el registro. Reinicia Windows para que el controlador aplique el nuevo presupuesto DXGI.",
                "⚠ Registry updated. Reboot Windows so the display driver applies the new DXGI budget.");
            lblVramActionNote.ForeColor = Amber;
        }
        else if (prof.TotalMb >= 9200)
        {
            lblVramActionNote.Text = T(
                "ℹ En GPUs de 12+ GB este ajuste aporta menos porcentaje útil; solo merece la pena si llenas casi toda la VRAM.",
                "ℹ On 12+ GB GPUs this yields a smaller % gain; only worth testing if you nearly fill your VRAM.");
            lblVramActionNote.ForeColor = TextMuted;
        }
        else
        {
            lblVramActionNote.Text = T(
                "✓ 100% reversible en 1 clic. Consejo: empieza por el nivel [2] Equilibrado o sube al [3] solo si te sigue faltando VRAM.",
                "✓ 100% 1-click reversible. Tip: start at [2] Balanced, or try [3] only if you still need more VRAM headroom.");
            lblVramActionNote.ForeColor = TextSoft;
        }

        if (pnlDxgiLiveBar != null) pnlDxgiLiveBar.Invalidate();
    }

    void AplicarNivelReservaVram(int levelId)
    {
        var prof = CalcularPerfilReservaVram();
        if (levelId < 1 || levelId >= prof.Levels.Count) return;
        var lv = prof.Levels[levelId];
        string arg = string.Format("set|{0}|{1}", lv.FragDisp, lv.CapDisp);
        EjecutarSysAccionConRefresco("vram-reserve", arg, !IsRunningAsAdmin(), delegate
        {
            vramNeedRebootBanner = true;
            ActualizarPanelReservaVram();
        });
    }

    void RestaurarReservaVram()
    {
        EjecutarSysAccionConRefresco("vram-reserve", "reset", !IsRunningAsAdmin(), delegate
        {
            vramNeedRebootBanner = true;
            ActualizarPanelReservaVram();
        });
    }

    void GuardarIdiomaYRecargar(string newLang)
    {
        langPref = newLang;
        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("lang=" + langPref);
            foreach (string s in prefCerrar) sb.AppendLine("cerrar=" + s);
            foreach (string s in prefMantener) sb.AppendLine("mantener=" + s);
            File.WriteAllText(prefsPath, sb.ToString(), Encoding.UTF8);
        }
        catch { }
        reopenForLanguage = true;
        Close();
    }

    void MostrarSelectorIdiomaModal()
    {
        string curTxt = langPref == "es"
            ? T("Español (manual)", "Spanish (manual)")
            : (langPref == "en" ? T("Inglés (manual)", "English (manual)") : T("Automático (según tu Windows)", "Automatic (Windows system)"));
        ShowInAppModal(
            "Idioma / Language",
            string.Format(
                T("Detectado automáticamente según tu Windows.\nIdioma activo ahora: {0}\n\nElige Español, English o Automático:",
                  "Detected automatically from your Windows display language.\nCurrently active: {0}\n\nChoose Español, English, or Auto:"),
                curTxt),
            "Español", delegate { GuardarIdiomaYRecargar("es"); },
            "English", delegate { GuardarIdiomaYRecargar("en"); },
            T("Automático (Windows)", "Auto (Windows)"), delegate { GuardarIdiomaYRecargar("auto"); });
    }

    void EnsurePdhQueries()
    {
        lock (pdhLock)
        {
            if (pdhQuery != IntPtr.Zero) return;
            try
            {
                IntPtr q = IntPtr.Zero, cp = IntPtr.Zero, cps = IntPtr.Zero, ca = IntPtr.Zero, cas = IntPtr.Zero, rs1 = IntPtr.Zero, rs2 = IntPtr.Zero;
                if (PdhOpenQuery(null, IntPtr.Zero, out q) == 0)
                {
                    PdhAddEnglishCounter(q, "\\GPU Process Memory(*)\\Local Usage", IntPtr.Zero, out cp);
                    PdhAddEnglishCounter(q, "\\GPU Process Memory(*)\\Shared Usage", IntPtr.Zero, out cps);
                    PdhAddEnglishCounter(q, "\\GPU Adapter Memory(*)\\Dedicated Usage", IntPtr.Zero, out ca);
                    PdhAddEnglishCounter(q, "\\GPU Adapter Memory(*)\\Shared Usage", IntPtr.Zero, out cas);
                    PdhAddEnglishCounter(q, "\\Memory\\Standby Cache Normal Priority Bytes", IntPtr.Zero, out rs1);
                    PdhAddEnglishCounter(q, "\\Memory\\Standby Cache Reserve Bytes", IntPtr.Zero, out rs2);
                    pdhQuery = q;
                    pdhProcCounter = cp;
                    pdhProcSharedCounter = cps;
                    pdhAdaptCounter = ca;
                    pdhAdaptSharedCounter = cas;
                    pdhRamStandbyNormal = rs1;
                    pdhRamStandbyReserve = rs2;
                }
            }
            catch { }
        }
    }

    void ClosePdhQueries()
    {
        lock (pdhLock)
        {
            if (pdhQuery != IntPtr.Zero)
            {
                try { PdhCloseQuery(pdhQuery); } catch { }
                pdhQuery = IntPtr.Zero;
                pdhProcCounter = IntPtr.Zero;
                pdhProcSharedCounter = IntPtr.Zero;
                pdhAdaptCounter = IntPtr.Zero;
                pdhAdaptSharedCounter = IntPtr.Zero;
                pdhRamStandbyNormal = IntPtr.Zero;
                pdhRamStandbyReserve = IntPtr.Zero;
            }
        }
    }

    IntPtr EnsurePdhBuf(int bytes)
    {
        if (pdhSharedMem == IntPtr.Zero || pdhSharedMemLen < bytes)
        {
            if (pdhSharedMem != IntPtr.Zero) Marshal.FreeHGlobal(pdhSharedMem);
            pdhSharedMemLen = Math.Max(bytes, 512 * 1024);
            pdhSharedMem = Marshal.AllocHGlobal(pdhSharedMemLen);
        }
        return pdhSharedMem;
    }

    void ReadPdhByPid(IntPtr counter, Dictionary<int, double> dest)
    {
        if (counter == IntPtr.Zero) return;
        uint sz = 0, cnt = 0;
        PdhGetFormattedCounterArray(counter, 0x00000400, ref sz, ref cnt, IntPtr.Zero);
        if (sz == 0 || cnt == 0) return;
        IntPtr mem = EnsurePdhBuf((int)sz);
        if (PdhGetFormattedCounterArray(counter, 0x00000400, ref sz, ref cnt, mem) == 0)
        {
            int itemSize = Marshal.SizeOf(typeof(PDH_ITEM));
            for (int i = 0; i < cnt; i++)
            {
                var it = (PDH_ITEM)Marshal.PtrToStructure(IntPtr.Add(mem, i * itemSize), typeof(PDH_ITEM));
                string name = Marshal.PtrToStringUni(it.szName);
                if (string.IsNullOrEmpty(name)) continue;
                var m = Regex.Match(name, @"pid_(\d+)");
                if (m.Success)
                {
                    int pid = int.Parse(m.Groups[1].Value);
                    double mb = it.longValue / 1048576.0;
                    double prev;
                    dest.TryGetValue(pid, out prev);
                    dest[pid] = prev + mb;
                }
            }
        }
    }

    double ReadPdhAdapterMb(IntPtr counter)
    {
        if (counter == IntPtr.Zero) return 0;
        double matched = -1, maxMb = 0;
        uint sz = 0, cnt = 0;
        PdhGetFormattedCounterArray(counter, 0x00000400, ref sz, ref cnt, IntPtr.Zero);
        if (sz == 0 || cnt == 0) return 0;
        IntPtr mem = EnsurePdhBuf((int)sz);
        if (PdhGetFormattedCounterArray(counter, 0x00000400, ref sz, ref cnt, mem) == 0)
        {
            int itemSize = Marshal.SizeOf(typeof(PDH_ITEM));
            for (int i = 0; i < cnt; i++)
            {
                var it = (PDH_ITEM)Marshal.PtrToStructure(IntPtr.Add(mem, i * itemSize), typeof(PDH_ITEM));
                string name = Marshal.PtrToStringUni(it.szName) ?? "";
                double mb = it.longValue / 1048576.0;
                if (!string.IsNullOrEmpty(gpuLuidTag) && name.IndexOf(gpuLuidTag, StringComparison.OrdinalIgnoreCase) >= 0)
                    matched = mb;
                if (mb > maxMb) maxMb = mb;
            }
        }
        return matched >= 0 ? matched : maxMb;
    }

    double ReadPdhScalarBytes(IntPtr counter)
    {
        if (counter == IntPtr.Zero) return 0;
        try
        {
            PDH_FMT_COUNTERVALUE val;
            if (PdhGetFormattedCounterValue(counter, 0x00000400, IntPtr.Zero, out val) == 0 && val.CStatus == 0)
                return Math.Max(0, (double)val.longValue);
        }
        catch { }
        return 0;
    }

    void CollectPdhCounters(out Dictionary<int, double> byPid, out double adapterMb, out double standbyGb)
    {
        byPid = new Dictionary<int, double>();
        adapterMb = 0;
        standbyGb = 0;
        lock (pdhLock)
        {
            EnsurePdhQueries();
            if (pdhQuery == IntPtr.Zero) return;
            try
            {
                if (PdhCollectQueryData(pdhQuery) != 0) { ClosePdhQueries(); return; }
                ReadPdhByPid(pdhProcCounter, byPid);
                double dedMb = ReadPdhAdapterMb(pdhAdaptCounter);
                if (gpuIsIntegrated)
                {
                    ReadPdhByPid(pdhProcSharedCounter, byPid);
                    adapterMb = dedMb + ReadPdhAdapterMb(pdhAdaptSharedCounter);
                }
                else
                {
                    adapterMb = dedMb;
                }
                double sbBytes = ReadPdhScalarBytes(pdhRamStandbyNormal) + ReadPdhScalarBytes(pdhRamStandbyReserve);
                if (sbBytes > 0) standbyGb = sbBytes / 1073741824.0;
            }
            catch { }
        }
    }

    void LeerRamSistemaValues(double pdhStandbyGb, out double usedGb, out double totalGb, out double cacheGb, out double freeGb)
    {
        usedGb = ramUsedGb;
        totalGb = ramTotalGb;
        cacheGb = ramCacheGb;
        freeGb = ramFreeGb;
        try
        {
            var ms = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)) };
            if (GlobalMemoryStatusEx(ref ms))
            {
                totalGb = ms.ullTotalPhys / 1073741824.0;
                double availGb = ms.ullAvailPhys / 1073741824.0;
                usedGb = Math.Max(0, totalGb - availGb);
                if (pdhStandbyGb > 0)
                {
                    cacheGb = Math.Min(availGb, pdhStandbyGb);
                }
                else
                {
                    PERFORMANCE_INFORMATION pi = new PERFORMANCE_INFORMATION();
                    pi.cb = Marshal.SizeOf(typeof(PERFORMANCE_INFORMATION));
                    if (GetPerformanceInfo(out pi, pi.cb))
                    {
                        double sysCacheGb = ((double)(ulong)pi.SystemCache * (double)(ulong)pi.PageSize) / 1073741824.0;
                        cacheGb = Math.Min(availGb, Math.Max(0, sysCacheGb));
                    }
                    else
                    {
                        cacheGb = 0;
                    }
                }
                freeGb = Math.Max(0, availGb - cacheGb);
            }
        }
        catch { }
    }

    void RastrearAppEnPrimerPlano()
    {
        try
        {
            IntPtr hw = GetForegroundWindow();
            if (hw == IntPtr.Zero) return;
            uint pidU = 0;
            GetWindowThreadProcessId(hw, out pidU);
            int pid = (int)pidU;
            int selfPid = Process.GetCurrentProcess().Id;
            if (pid <= 0 || pid == selfPid) return;
            using (var p = Process.GetProcessById(pid))
            {
                string n = p.ProcessName;
                if (!string.IsNullOrEmpty(n) && !WinSystemNames.Contains(n))
                {
                    lastExternalFgPid = pid;
                    lastExternalFgName = n;
                }
            }
        }
        catch { }
    }

    Dictionary<int, double> LeerRamPrivadaPorPid()
    {
        var map = new Dictionary<int, double>();
        lock (pdhLock)
        {
            if (privateMemBuf == IntPtr.Zero)
            {
                privateMemBufLen = 1024 * 1024;
                privateMemBuf = Marshal.AllocHGlobal(privateMemBufLen);
            }
            try
            {
                int retLen;
                int status;
                while ((status = NtQuerySystemInformation(5, privateMemBuf, privateMemBufLen, out retLen)) == unchecked((int)0xC0000004))
                {
                    Marshal.FreeHGlobal(privateMemBuf);
                    privateMemBufLen = Math.Max(retLen + 65536, privateMemBufLen * 2);
                    privateMemBuf = Marshal.AllocHGlobal(privateMemBufLen);
                }
                if (status != 0) return map;
                IntPtr cur = privateMemBuf;
                while (true)
                {
                    var spi = (SYSTEM_PROCESS_INFORMATION)Marshal.PtrToStructure(cur, typeof(SYSTEM_PROCESS_INFORMATION));
                    int pid = spi.UniqueProcessId.ToInt32();
                    if (pid > 0) map[pid] = spi.WorkingSetPrivateSize / 1048576.0;
                    if (spi.NextEntryOffset == 0) break;
                    cur = IntPtr.Add(cur, (int)spi.NextEntryOffset);
                }
            }
            catch { }
        }
        return map;
    }

    Dictionary<int, string> LeerWebViewOwnersRapido(List<int> wvPids)
    {
        var result = new Dictionary<int, string>();
        if (wvPids.Count == 0) return result;
        bool needsWmi = false;
        lock (wvOwnerCache)
        {
            foreach (int pid in wvPids)
            {
                string cached;
                if (wvOwnerCache.TryGetValue(pid, out cached)) { if (!string.IsNullOrEmpty(cached)) result[pid] = cached; }
                else needsWmi = true;
            }
        }
        if (!needsWmi) return result;

        try
        {
            var cmds = new Dictionary<int, string>();
            var parents = new Dictionary<int, int>();
            using (var searcher = new ManagementObjectSearcher("SELECT ProcessId, ParentProcessId, CommandLine FROM Win32_Process WHERE Name='msedgewebview2.exe'"))
            using (var res = searcher.Get())
            {
                foreach (ManagementObject obj in res)
                {
                    using (obj)
                    {
                        int pid = Convert.ToInt32(obj["ProcessId"]);
                        int ppid = obj["ParentProcessId"] != null ? Convert.ToInt32(obj["ParentProcessId"]) : 0;
                        cmds[pid] = obj["CommandLine"] != null ? obj["CommandLine"].ToString() : "";
                        parents[pid] = ppid;
                    }
                }
            }
            lock (wvOwnerCache)
            {
                foreach (int pid in wvPids)
                {
                    string owner = "";
                    string cmd;
                    if (cmds.TryGetValue(pid, out cmd))
                    {
                        var m = Regex.Match(cmd, @"--webview-exe-name=([^\s""]+?)(?:\.exe)?(?:\s|""|$)", RegexOptions.IgnoreCase);
                        if (m.Success) owner = m.Groups[1].Value;
                        else
                        {
                            int ppid;
                            string pcmd;
                            if (parents.TryGetValue(pid, out ppid) && cmds.TryGetValue(ppid, out pcmd))
                            {
                                var m2 = Regex.Match(pcmd, @"--webview-exe-name=([^\s""]+?)(?:\.exe)?(?:\s|""|$)", RegexOptions.IgnoreCase);
                                if (m2.Success) owner = m2.Groups[1].Value;
                            }
                        }
                    }
                    wvOwnerCache[pid] = owner;
                    if (!string.IsNullOrEmpty(owner)) result[pid] = owner;
                }
            }
        }
        catch { }
        return result;
    }

    void TrimSelfMemory()
    {
        try
        {
            SetProcessWorkingSetSizeEx(GetCurrentProcess(), new IntPtr(-1), new IntPtr(-1), 0);
        }
        catch { }
    }

    TelemetrySnapshot CapturarSnapshot()
    {
        RastrearAppEnPrimerPlano();

        Dictionary<int, double> vramByPid;
        double adapterMb;
        double pdhStandbyGb;
        CollectPdhCounters(out vramByPid, out adapterMb, out pdhStandbyGb);

        double ramUsed, ramTotal, ramCache, ramFree;
        LeerRamSistemaValues(pdhStandbyGb, out ramUsed, out ramTotal, out ramCache, out ramFree);
        var ramByPid = LeerRamPrivadaPorPid();

        int mySession = Process.GetCurrentProcess().SessionId;
        int selfPid = Process.GetCurrentProcess().Id;

        var procs = Process.GetProcesses();
        var wvPids = new List<int>();
        foreach (var p in procs)
        {
            try
            {
                if (p.SessionId == mySession && string.Equals(p.ProcessName, "msedgewebview2", StringComparison.OrdinalIgnoreCase))
                    wvPids.Add(p.Id);
            }
            catch { }
        }
        var wvOwners = LeerWebViewOwnersRapido(wvPids);

        double osVram = 0, protVram = 0, appsVram = 0, allPidVram = 0;
        double browserVram = 0, cefVram = 0, overlayVram = 0;
        double selfVram = 0, selfRam = 0;
        int browserCnt = 0, cefCnt = 0, overlayCnt = 0;

        var seenPids = new HashSet<int>();
        var grupos = new Dictionary<string, AppRow>(StringComparer.OrdinalIgnoreCase);
        var titulos = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var p in procs)
        {
            try
            {
                seenPids.Add(p.Id);
                string rawName = p.ProcessName;
                string groupName = rawName;
                if (string.Equals(rawName, "msedgewebview2", StringComparison.OrdinalIgnoreCase))
                {
                    string owner;
                    if (wvOwners.TryGetValue(p.Id, out owner) && !string.IsNullOrEmpty(owner))
                        groupName = owner;
                }

                double vmb;
                vramByPid.TryGetValue(p.Id, out vmb);
                allPidVram += vmb;

                double rmb;
                if (!ramByPid.TryGetValue(p.Id, out rmb))
                    rmb = p.PrivateMemorySize64 / 1048576.0;

                if (p.Id == selfPid)
                {
                    selfVram = vmb;
                    selfRam = rmb;
                    osVram += vmb;
                    continue;
                }

                if (WinSystemNames.Contains(groupName) || WinSystemNames.Contains(rawName))
                {
                    osVram += vmb;
                    continue;
                }
                if (p.SessionId != mySession) continue;

                if (BrowsersList.Contains(groupName)) browserVram += vmb;
                else if (CefClientsList.Contains(groupName)) cefVram += vmb;
                if (OverlaysList.Contains(groupName) || groupName.IndexOf("wallpaper", StringComparison.OrdinalIgnoreCase) >= 0) overlayVram += vmb;

                bool prot = Protegidos.Contains(groupName);
                if (!prot && !IsRunningAsAdmin() && !CanTerminateProcess(p.Id)) prot = true;
                AppRow row;
                if (!grupos.TryGetValue(groupName, out row))
                {
                    row = new AppRow { Name = groupName, Display = groupName, IsProtected = prot };
                    grupos[groupName] = row;
                }
                else if (prot)
                {
                    row.IsProtected = true;
                }
                row.VramMb += vmb;
                row.RamMb += rmb;
                row.Count += 1;

                if (!titulos.ContainsKey(groupName) && p.MainWindowHandle != IntPtr.Zero)
                {
                    string t = p.MainWindowTitle;
                    if (!string.IsNullOrEmpty(t))
                    {
                        if (t.Length > 28) t = t.Substring(0, 25) + "...";
                        titulos[groupName] = t;
                    }
                }
            }
            catch { }
            finally { p.Dispose(); }
        }

        foreach (var kv in vramByPid)
        {
            if (!seenPids.Contains(kv.Key)) { allPidVram += kv.Value; osVram += kv.Value; }
        }

        AppRow activeGameRow = null;
        AppRow fgRow = null;
        var rows = new List<AppRow>();
        foreach (var row in grupos.Values)
        {
            if (!row.IsProtected && row.VramMb >= 500.0 && !RecomendadosCerrar.Contains(row.Name) && !MantenerPorDefecto.Contains(row.Name))
            {
                row.IsProtected = true;
                row.IsActiveGame = true;
            }
            row.IsHeavy = (row.RamMb >= 250.0 || row.VramMb >= 150.0);

            if (row.IsActiveGame && (activeGameRow == null || row.VramMb > activeGameRow.VramMb))
                activeGameRow = row;
            if (!string.IsNullOrEmpty(lastExternalFgName) && string.Equals(row.Name, lastExternalFgName, StringComparison.OrdinalIgnoreCase))
                fgRow = row;

            if (row.IsProtected) protVram += row.VramMb;
            else appsVram += row.VramMb;

            if (BrowsersList.Contains(row.Name)) browserCnt++;
            else if (CefClientsList.Contains(row.Name)) cefCnt++;
            if (OverlaysList.Contains(row.Name) || row.Name.IndexOf("wallpaper", StringComparison.OrdinalIgnoreCase) >= 0) overlayCnt++;

            string title;
            bool tieneVentana = titulos.TryGetValue(row.Name, out title);
            if (!tieneVentana && row.VramMb < 0.1 && row.RamMb < 1.5 && !RecomendadosCerrar.Contains(row.Name) &&
                !row.IsProtected && !MantenerPorDefecto.Contains(row.Name))
                continue;

            if (tieneVentana) row.Display = row.Name + " (" + title + ")";
            row.RecommendClose = CalcularRecomendado(row);
            row.StatusText = DescribirEstado(row);
            rows.Add(row);
        }

        string activeLabel = "";
        double activeVram = 0, activeRam = 0;
        if (activeGameRow != null)
        {
            activeLabel = activeGameRow.Name + T(" (Juego activo)", " (Active game)");
            activeVram = activeGameRow.VramMb;
            activeRam = activeGameRow.RamMb;
        }
        else if (fgRow != null)
        {
            activeLabel = fgRow.Name + T(" (App en uso)", " (Active app)");
            activeVram = fgRow.VramMb;
            activeRam = fgRow.RamMb;
        }
        else
        {
            activeLabel = "VRAM & RAM Optimizer" + T(" (Esta app)", " (This app)");
            activeVram = selfVram;
            activeRam = selfRam;
        }

        double driverWddmOverhead = adapterMb > allPidVram ? (adapterMb - allPidVram) : 0;
        return new TelemetrySnapshot
        {
            GpuUsedMb = adapterMb,
            WindowsVramMb = Math.Round(osVram + driverWddmOverhead),
            AppsCloseableVramMb = Math.Round(appsVram),
            ProtectedVramMb = Math.Round(protVram),
            BrowserVramMb = Math.Round(browserVram),
            BrowserCount = browserCnt,
            CefClientVramMb = Math.Round(cefVram),
            CefClientCount = cefCnt,
            OverlayCount = overlayCnt,
            OverlayVramMb = Math.Round(overlayVram),
            RamTotalGb = ramTotal,
            RamUsedGb = ramUsed,
            RamCacheGb = ramCache,
            RamFreeGb = ramFree,
            ActiveAppLabel = activeLabel,
            ActiveAppVramMb = Math.Round(activeVram, 1),
            ActiveAppRamMb = Math.Round(activeRam),
            SelfVramMb = Math.Round(selfVram, 1),
            SelfRamMb = Math.Round(selfRam),
            Rows = rows
        };
    }

    void SolicitarRefrescoAsync(bool usarPreseleccion, bool feedbackManual)
    {
        if (usarPreseleccion) pendingPreselect = true;
        if (Interlocked.CompareExchange(ref isRefreshing, 1, 0) != 0) return;

        if (feedbackManual && btnRefrescar != null)
            btnRefrescar.Enabled = false;

        ThreadPool.QueueUserWorkItem(delegate
        {
            TelemetrySnapshot snap = null;
            try { snap = CapturarSnapshot(); }
            catch { }
            try
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke((Action)(() =>
                    {
                        try
                        {
                            if (!IsDisposed && snap != null) AplicarSnapshot(snap);
                            snapshotTickCount++;
                            if (snapshotTickCount % 6 == 1) TrimSelfMemory();
                        }
                        finally
                        {
                            if (btnRefrescar != null) btnRefrescar.Enabled = true;
                            Interlocked.Exchange(ref isRefreshing, 0);
                        }
                    }));
                    return;
                }
            }
            catch { }
            Interlocked.Exchange(ref isRefreshing, 0);
        });
    }

    void CargarProgramasSync(bool usarPreseleccion)
    {
        if (usarPreseleccion) pendingPreselect = true;
        AplicarSnapshot(CapturarSnapshot());
    }

    void AplicarSnapshot(TelemetrySnapshot snap)
    {
        lastSnapshot = snap;
        gpuUsedMb = snap.GpuUsedMb;
        windowsVramMb = snap.WindowsVramMb;
        appsCloseableVramMb = snap.AppsCloseableVramMb;
        protectedVramMb = snap.ProtectedVramMb;
        ramTotalGb = snap.RamTotalGb;
        ramUsedGb = snap.RamUsedGb;
        ramCacheGb = snap.RamCacheGb;
        ramFreeGb = snap.RamFreeGb;
        ActualizarPanelGpu();

        allLoadedRows.Clear();
        allLoadedRows.AddRange(snap.Rows);

        bool applyInit = pendingPreselect || !hasAppliedInitialSelection;
        if (applyInit)
        {
            pendingPreselect = false;
            hasAppliedInitialSelection = true;
            foreach (var row in allLoadedRows)
            {
                if (!row.IsProtected && row.RecommendClose) checkedSet.Add(row.Name);
                else checkedSet.Remove(row.Name);
            }
        }
        ReconstruirListaFiltrada(false);
        ActualizarTextosEstado();
        if (activeTab == 1) RecalcularTweaksDinamicos();
    }

    void ReconstruirListaFiltrada(bool forzarReconstruccion)
    {
        string q = txtFilter != null ? txtFilter.Text.Trim() : "";
        var filtered = new List<AppRow>();
        foreach (var row in allLoadedRows)
        {
            if (string.IsNullOrEmpty(q) || row.Display.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                filtered.Add(row);
        }

        // During live auto-refresh ticks, preserve current visual row order so items don't jump under the mouse
        if (!forzarReconstruccion && lvApps.Items.Count > 0)
        {
            var byName = new Dictionary<string, AppRow>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in filtered) byName[r.Name] = r;

            bool exactSameSet = (lvApps.Items.Count == filtered.Count);
            if (exactSameSet)
            {
                for (int i = 0; i < lvApps.Items.Count; i++)
                {
                    var prev = lvApps.Items[i].Tag as AppRow;
                    if (prev == null || !byName.ContainsKey(prev.Name)) { exactSameSet = false; break; }
                }
            }

            if (exactSameSet)
            {
                for (int i = 0; i < lvApps.Items.Count; i++)
                {
                    var prev = (AppRow)lvApps.Items[i].Tag;
                    var row = byName[prev.Name];
                    var dr = lvApps.Items[i];
                    dr.Tag = row;
                    string c1 = Math.Round(row.VramMb, 1).ToString("0.0") + " MB";
                    string c2 = Math.Round(row.RamMb).ToString("N0") + " MB";
                    string c4 = row.Count.ToString();
                    bool dirty = false;
                    if (dr.SubItems[0].Text != row.Display) { dr.SubItems[0].Text = row.Display; dirty = true; }
                    if (dr.SubItems[1].Text != c1) { dr.SubItems[1].Text = c1; dirty = true; }
                    if (dr.SubItems[2].Text != c2) { dr.SubItems[2].Text = c2; dirty = true; }
                    if (dr.SubItems[3].Text != row.StatusText) { dr.SubItems[3].Text = row.StatusText; dirty = true; }
                    if (dr.SubItems[4].Text != c4) { dr.SubItems[4].Text = c4; dirty = true; }
                    ApplySubItemColors(dr, row);
                    if (dirty) lvApps.InvalidateRow(i);
                }
                return;
            }
        }

        filtered.Sort(new Comparison<AppRow>(CompararFilas));

        int topIdx = lvApps.TopIndex;
        lvApps.BeginUpdate();
        lvApps.Items.Clear();
        for (int i = 0; i < filtered.Count; i++)
        {
            var row = filtered[i];
            var dr = new DarkRow(row.Display) { Tag = row };
            dr.AddCell(Math.Round(row.VramMb, 1).ToString("0.0") + " MB", TextMain);
            dr.AddCell(Math.Round(row.RamMb).ToString("N0") + " MB", TextSoft);
            dr.AddCell(row.StatusText, TextMuted);
            dr.AddCell(row.Count.ToString(), TextMuted);
            ApplySubItemColors(dr, row);
            lvApps.Items.Add(dr);
        }
        lvApps.TopIndex = topIdx;
        lvApps.EndUpdate();
        AjustarColumnasApps();
    }

    void ApplySubItemColors(DarkRow dr, AppRow row)
    {
        dr.SubItems[0].ForeColor = row.IsProtected ? TextMuted : TextMain;
        dr.SubItems[1].ForeColor = row.IsProtected ? TextMuted : (row.VramMb >= 100.0 ? EmberHover : (row.VramMb >= 15.0 ? Amber : TextMain));
        dr.SubItems[2].ForeColor = row.IsProtected ? TextMuted : (row.RamMb >= 300.0 ? TextMain : TextSoft);
        dr.SubItems[3].ForeColor = row.IsProtected ? TextMuted : (row.RecommendClose ? Emerald : (row.IsHeavy ? Amber : (MantenerPorDefecto.Contains(row.Name) ? IceBlue : TextMuted)));
        dr.SubItems[4].ForeColor = TextMuted;
    }

    void ActualizarPanelGpu()
    {
        long effPool = GetEffectiveVramPoolMb();
        double totalAppsMb = Math.Round(appsCloseableVramMb + protectedVramMb);
        if (gpuUsedMb > 0 && effPool > 0)
        {
            double pct = Math.Round((gpuUsedMb / effPool) * 100.0);
            lblGpuTotalInfo.Text = string.Format("{0:N0} / {1:N0} MB ({2}%)", Math.Round(gpuUsedMb), effPool, pct);
            double libreMb = Math.Max(0, effPool - Math.Round(gpuUsedMb));
            double libreGb = libreMb / 1024.0;
            string fullTxt = string.Format(
                T("Win: {0:N0} MB · Apps: {1:N0} MB · Libre: {2:0.0} GB ({3:N0} MB)",
                  "Win: {0:N0} MB · Apps: {1:N0} MB · Free: {2:0.0} GB ({3:N0} MB)"),
                windowsVramMb, totalAppsMb, libreGb, libreMb);
            int availW = lblWinVramPill.Width > 40 ? lblWinVramPill.Width : 316;
            if (TextRenderer.MeasureText(fullTxt, lblWinVramPill.Font).Width <= availW)
                lblWinVramPill.Text = fullTxt;
            else
                lblWinVramPill.Text = string.Format(
                    T("Win: {0:N0} MB · Apps: {1:N0} MB · Libre: {2:0.0} GB",
                      "Win: {0:N0} MB · Apps: {1:N0} MB · Free: {2:0.0} GB"),
                    windowsVramMb, totalAppsMb, libreGb);
        }
        else
        {
            lblGpuTotalInfo.Text = string.Format("{0:N0} MB", Math.Round(windowsVramMb + totalAppsMb));
            lblWinVramPill.Text = string.Format(T("Win: {0:N0} MB · Apps: {1:N0} MB", "Win: {0:N0} MB · Apps: {1:N0} MB"), windowsVramMb, totalAppsMb);
        }

        if (ramTotalGb > 0)
        {
            double availGb = ramCacheGb + ramFreeGb;
            lblRamPc.Text = string.Format("{0:0.0} / {1:0.0} GB", ramUsedGb, ramTotalGb);
            string ramFull = string.Format(
                T("Disponible: {0:0.0} GB ({1:0.0} libre + {2:0.0} en espera)", "Available: {0:0.0} GB ({1:0.0} free + {2:0.0} standby)"),
                availGb, ramFreeGb, ramCacheGb);
            int rW = lblRamSub.Width > 40 ? lblRamSub.Width : 316;
            if (TextRenderer.MeasureText(ramFull, lblRamSub.Font).Width <= rW)
                lblRamSub.Text = ramFull;
            else
                lblRamSub.Text = string.Format(
                    T("Disponible: {0:0.0} GB ({1:0.0} + {2:0.0} espera)", "Available: {0:0.0} GB ({1:0.0} + {2:0.0} standby)"),
                    availGb, ramFreeGb, ramCacheGb);
        }

        pnlVramBar.Invalidate();
        pnlRamBar.Invalidate();
    }

    // --- Dynamic PC & GPU Checks (Sub-tab 0 = ONLY internal Windows settings, Sub-tab 1 = General In-Game) ---
    int RegInt(string key, string valName, int defVal)
    {
        try { object v = Registry.GetValue(key, valName, null); if (v is int) return (int)v; } catch { }
        return defVal;
    }

    string RegStr(string key, string valName)
    {
        try { object v = Registry.GetValue(key, valName, null); return v != null ? v.ToString() : null; } catch { return null; }
    }

    int CountIGpuOffloadEntries()
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\DirectX\UserGpuPreferences"))
            {
                if (k == null) return 0;
                int c = 0;
                foreach (string name in k.GetValueNames())
                {
                    object val = k.GetValue(name);
                    if (val != null && val.ToString().IndexOf("GpuPreference=1", StringComparison.OrdinalIgnoreCase) >= 0) c++;
                }
                return c;
            }
        }
        catch { return 0; }
    }

    void RecalcularTweaksDinamicos()
    {
        ConstruirTweaksWindows();
        ConstruirTweaksJuego();
        UpdateTweakToolbar();
        ActualizarTitulosTweaks();
        ReconstruirTablaTweaks();
    }

    void ConstruirTweaksWindows()
    {
        winTweaks.Clear();
        long effMb = GetEffectiveVramPoolMb();
        bool tightVram = gpuIsIntegrated || (effMb > 0 && effMb <= 6500);
        bool highVram = !gpuIsIntegrated && effMb >= 10500;
        int screens = Screen.AllScreens.Length;
        bool hasIgpu = false, hasDgpu = false;
        foreach (var g in allGpus) { if (g.IsIntegrated) hasIgpu = true; else hasDgpu = true; }
        bool dualGpu = allGpus.Count > 1 && hasIgpu && hasDgpu;

        string wp = RegStr(@"HKEY_CURRENT_USER\Control Panel\Desktop", "WallPaper") ?? "";
        int transp = RegInt(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 1);
        int fx = RegInt(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", 0);
        int thumb = RegInt(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\DWM", "AlwaysHibernateThumbnails", 1);
        int aero = RegInt(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\DWM", "EnableAeroPeek", 1);
        int tbAnim = RegInt(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAnimations", 1);
        int lvAlpha = RegInt(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ListviewAlphaSelect", 1);
        int lvShadow = RegInt(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ListviewShadow", 1);
        int widgetsDa = RegInt(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarDa", 1);
        int searchHl = RegInt(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Search", "IsDynamicSearchBoxEnabled", 1);
        int dvr = RegInt(@"HKEY_CURRENT_USER\System\GameConfigStore", "GameDVR_Enabled", 1);
        int appCap = RegInt(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 1);
        int gameMode = RegInt(@"HKEY_CURRENT_USER\Software\Microsoft\GameBar", "AutoGameModeEnabled", 1);
        int gbPanel = RegInt(@"HKEY_CURRENT_USER\Software\Microsoft\GameBar", "ShowStartupPanel", 1);
        int gbNexus = RegInt(@"HKEY_CURRENT_USER\Software\Microsoft\GameBar", "UseNexusForGameBarEnabled", 1);
        int ambLight = RegInt(@"HKEY_CURRENT_USER\Software\Microsoft\Lighting", "AmbientLightingEnabled", 0);
        int hags = RegInt(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", -1);
        int mpo = RegInt(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\Dwm", "OverlayTestMode", -1);

        int dragVal = 1;
        try { SpiGet(0x26, 0, ref dragVal, 0); } catch { }
        int[] maArr = new int[] { 8, 1 };
        try { SpiArr(0x48, 8, maArr, 0); } catch { }

        string sApp  = T("✓ Aplicado", "✓ Applied");
        string sPend = T("✗ No aplicado", "✗ Pending");
        string sSys  = T("⚙ Config. Windows", "⚙ Windows Setting");
        int n = 1;

        // 1. Wallpaper sólido
        bool wpOk = string.IsNullOrEmpty(wp);
        int wpScore = (tightVram || screens > 1) ? 9 : (highVram ? 6 : 8);
        winTweaks.Add(new TweakEntry
        {
            Key = "wallpaper", Order = n++,
            Title = T("Fondo de escritorio sólido negro (sin textura en DWM)", "Solid black desktop wallpaper (no DWM wallpaper texture)"),
            Status = wpOk ? TweakStatus.Applied : TweakStatus.Pending, StatusLabel = wpOk ? sApp : sPend,
            Score = wpScore, ImpactRank = 3, SavingsLabel = T("Bastante · 60–220 MB", "High · 60–220 MB"),
            DetailText = wpOk ? T("Check PC: fondo sólido activo (sin bitmap en DWM).", "PC Check: solid wallpaper active (0 DWM texture bitmap).")
                              : string.Format(T("Check PC: imagen activa ({0} pantalla(s)) ocupando texturas DWM.", "PC Check: image wallpaper loaded across {0} monitor(s)."), screens),
            Pros = T("Libera la textura descomprimida del escritorio al instante; reversible en 1 clic.", "Immediately frees uncompressed desktop DWM texture memory; 1-click reversible."),
            Contras = T("Escritorio negro mientras el ajuste esté activo.", "Plain black desktop background while applied."),
            CanApplyHkcu = true, CanRevertHkcu = true
        });

        // 2. GameDVR
        bool dvrOk = (dvr == 0 && appCap == 0);
        winTweaks.Add(new TweakEntry
        {
            Key = "gamedvr", Order = n++,
            Title = T("Desactivar grabación pasiva de Windows (GameDVR / Capturas)", "Disable Windows background capture (GameDVR)"),
            Status = dvrOk ? TweakStatus.Applied : TweakStatus.Pending, StatusLabel = dvrOk ? sApp : sPend,
            Score = 9, ImpactRank = 3, SavingsLabel = T("Bastante · 100–350 MB", "High · 100–350 MB"),
            DetailText = dvrOk ? T("Check PC: GameDVR_Enabled=0 y AppCaptureEnabled=0.", "PC Check: GameDVR_Enabled=0 & AppCaptureEnabled=0.")
                               : T("Check PC: buffer circular de grabación Windows activo en HKCU.", "PC Check: Windows background clip capture buffer is still active."),
            Pros = T("Evita búfer continuo en VRAM y carga de encoder sin tocar calidad visual del juego.", "Stops constant circular VRAM buffer allocation with zero visual loss in games."),
            Contras = T("Desactiva la grabación automática retroactiva de clips con Win+G.", "Disables automatic background 'Record what happened' clip capture."),
            CanApplyHkcu = true, CanRevertHkcu = true
        });

        // 3. Flush DWM bloat via Explorer restart
        bool dwmOk = cacheSesionActiva || (windowsOptimizado && windowsVramMb < 420);
        int dwmScore = windowsVramMb >= 420 ? 10 : (tightVram ? 9 : 7);
        winTweaks.Add(new TweakEntry
        {
            Key = "dwmflush", Order = n++,
            Title = T("Vaciar fragmentación DWM / Explorer (reinicio limpio único)", "Flush accumulated DWM / Explorer VRAM bloat"),
            Status = dwmOk ? TweakStatus.Applied : TweakStatus.Pending, StatusLabel = dwmOk ? sApp : sPend,
            Score = dwmScore, ImpactRank = 3, SavingsLabel = T("Bastante · 150–600 MB", "High · 150–600 MB"),
            DetailText = string.Format(T("Check PC: Windows (SO/DWM) consume ahora {0:N0} MB.", "PC Check: Windows (OS/DWM) currently occupies {0:N0} MB."), windowsVramMb),
            Pros = T("Recupera memoria gráfica fragmentada tras horas de escritorio sin reiniciar Windows.", "Reclaims fragmented DWM surfaces accumulated during desktop sessions without rebooting."),
            Contras = T("Breve pantalla negra de ~1 s mientras reinicia Explorer.", "Brief ~1s screen flash as Explorer restarts."),
            CanApplyHkcu = true, CanRevertHkcu = false
        });

        // 4. Transparency
        bool trOk = (transp == 0);
        winTweaks.Add(new TweakEntry
        {
            Key = "transparency", Order = n++,
            Title = T("Desactivar transparencia Acrylic / Mica en ventanas y barra", "Disable Windows Acrylic / Mica glass transparency"),
            Status = trOk ? TweakStatus.Applied : TweakStatus.Pending, StatusLabel = trOk ? sApp : sPend,
            Score = tightVram ? 9 : (highVram ? 6 : 8), ImpactRank = 2, SavingsLabel = T("Moderado · 40–120 MB", "Moderate · 40–120 MB"),
            DetailText = trOk ? T("Check PC: EnableTransparency=0.", "PC Check: EnableTransparency=0.") : T("Check PC: transparencia Mica/Acrylic activa en Windows.", "PC Check: glass transparency shaders currently active."),
            Pros = T("Elimina pases de desenfoque en DWM y acelera el escritorio.", "Removes DWM blur shader passes cleanly."),
            Contras = T("Barra de tareas y menús con color sólido plano.", "Solid flat menus & taskbar instead of translucent glass."),
            CanApplyHkcu = true, CanRevertHkcu = true
        });

        // 5. VisualFXSetting
        bool fxOk = (fx == 3);
        winTweaks.Add(new TweakEntry
        {
            Key = "visualfx", Order = n++,
            Title = T("Ajustar efectos visuales a Rendimiento (fuentes nítidas ON)", "Set Windows Visual Effects to Best Performance (ClearType kept ON)"),
            Status = fxOk ? TweakStatus.Applied : TweakStatus.Pending, StatusLabel = fxOk ? sApp : sPend,
            Score = tightVram ? 9 : 7, ImpactRank = 2, SavingsLabel = T("Moderado · 35–100 MB", "Moderate · 35–100 MB"),
            DetailText = fxOk ? T("Check PC: VisualFXSetting=3 (animaciones de menú/sombras OFF).", "PC Check: VisualFXSetting=3 applied.") : T("Check PC: efectos visuales completos de Windows activos.", "PC Check: full Windows UI fade/animation effects active."),
            Pros = T("Menos superficies temporales DWM y texto legible al conservar suavizado de fuentes.", "Cuts transient DWM surfaces while keeping crisp font smoothing."),
            Contras = T("Ventanas y menús aparecen directo sin animaciones.", "Menus open instantly without fade transitions."),
            CanApplyHkcu = true, CanRevertHkcu = true
        });

        // 6. DWM Thumbnail Cache
        bool thOk = (thumb == 0);
        winTweaks.Add(new TweakEntry
        {
            Key = "thumbnails", Order = n++,
            Title = T("Desactivar caché de miniaturas de ventanas en DWM", "Disable DWM minimized window thumbnail cache"),
            Status = thOk ? TweakStatus.Applied : TweakStatus.Pending, StatusLabel = thOk ? sApp : sPend,
            Score = 9, ImpactRank = 2, SavingsLabel = T("Moderado · 40–140 MB", "Moderate · 40–140 MB"),
            DetailText = thOk ? T("Check PC: AlwaysHibernateThumbnails=0.", "PC Check: AlwaysHibernateThumbnails=0.") : T("Check PC: Windows retiene texturas de ventanas minimizadas en VRAM.", "PC Check: Windows caches live surface thumbnails for minimized windows."),
            Pros = T("Evita guardar vistas previas en GPU cuando minimizas ventanas.", "Prevents Windows from retaining GPU textures for minimized apps."),
            Contras = T("Al pasar por la barra de tareas verás título/icono en vez de miniatura viva.", "Taskbar hover shows window title/icon instead of live preview."),
            CanApplyHkcu = true, CanRevertHkcu = true
        });

        // 7. Aero Peek
        bool apOk = (aero == 0);
        winTweaks.Add(new TweakEntry
        {
            Key = "aeropeek", Order = n++,
            Title = T("Desactivar Aero Peek en barra de tareas", "Disable taskbar Aero Peek preview"),
            Status = apOk ? TweakStatus.Applied : TweakStatus.Pending, StatusLabel = apOk ? sApp : sPend,
            Score = 8, ImpactRank = 1, SavingsLabel = T("Poco · 15–50 MB", "Low · 15–50 MB"),
            DetailText = apOk ? T("Check PC: EnableAeroPeek=0.", "PC Check: EnableAeroPeek=0.") : T("Check PC: EnableAeroPeek activo.", "PC Check: Aero Peek composition active."),
            Pros = T("Quita composiciones fantasma al mover el ratón por la esquina.", "Drops transparent desktop-peek compositing buffers."),
            Contras = T("Desactiva la vista transparente al pasar el cursor sobre 'Mostrar escritorio'.", "Hovering 'Show Desktop' edge won't turn windows translucent."),
            CanApplyHkcu = true, CanRevertHkcu = true
        });

        // 8. Taskbar & Listview shadows
        bool tbOk = (tbAnim == 0 && lvAlpha == 0 && lvShadow == 0);
        winTweaks.Add(new TweakEntry
        {
            Key = "taskbareffects", Order = n++,
            Title = T("Desactivar sombras de selección y animaciones de barra de tareas", "Disable taskbar animations, alpha selection & icon shadows"),
            Status = tbOk ? TweakStatus.Applied : TweakStatus.Pending, StatusLabel = tbOk ? sApp : sPend,
            Score = 8, ImpactRank = 1, SavingsLabel = T("Poco · 20–55 MB", "Low · 20–55 MB"),
            DetailText = tbOk ? T("Check PC: TaskbarAnimations=0, ListviewAlphaSelect=0, ListviewShadow=0.", "PC Check: taskbar & listview alpha effects disabled.") : T("Check PC: sombras y transparencias del Explorador activas.", "PC Check: Explorer shadows & alpha select active."),
            Pros = T("Reduce capas alpha en Explorer sin afectar al aspecto de tus juegos.", "Reduces Explorer alpha composition layers cleanly."),
            Contras = T("Menos sombras decorativas bajo iconos del escritorio.", "Subtle icon drop-shadows removed on desktop."),
            CanApplyHkcu = true, CanRevertHkcu = true
        });

        // 9. Windows Game Mode
        bool gmOk = (gameMode == 1);
        winTweaks.Add(new TweakEntry
        {
            Key = "gamemode", Order = n++,
            Title = T("Activar Modo Juego nativo de Windows (prioridad GPU)", "Enable native Windows Game Mode (GPU priority)"),
            Status = gmOk ? TweakStatus.Applied : TweakStatus.Pending, StatusLabel = gmOk ? sApp : sPend,
            Score = 9, ImpactRank = 1, SavingsLabel = T("Poco + estab. · 15–45 MB", "Low + stab. · 15–45 MB"),
            DetailText = gmOk ? T("Check PC: AutoGameModeEnabled=1.", "PC Check: AutoGameModeEnabled=1.") : T("Check PC: Modo Juego desactivado en Windows.", "PC Check: Windows Game Mode is currently OFF."),
            Pros = T("Indica a WDDM que priorice el juego en primer plano frente a tareas del sistema.", "Signals Windows scheduler & WDDM to prioritize foreground game workloads."),
            Contras = T("Ningún contra práctico en PC gaming moderno.", "Virtually no downside on Windows 10/11."),
            CanApplyHkcu = true, CanRevertHkcu = true
        });

        // 10. Game Bar popup & controller hook
        bool gbpOk = (gbPanel == 0 && gbNexus == 0);
        winTweaks.Add(new TweakEntry
        {
            Key = "gamebarpop", Order = n++,
            Title = T("Desactivar panel emergente Game Bar y enlace del botón guía", "Disable Xbox Game Bar startup popup & controller button hook"),
            Status = gbpOk ? TweakStatus.Applied : TweakStatus.Pending, StatusLabel = gbpOk ? sApp : sPend,
            Score = 8, ImpactRank = 1, SavingsLabel = T("Poco · 20–60 MB", "Low · 20–60 MB"),
            DetailText = gbpOk ? T("Check PC: ShowStartupPanel=0 y UseNexusForGameBarEnabled=0.", "PC Check: Game Bar auto-panel & guide hook disabled.") : T("Check PC: Game Bar habilitada al pulsar botón guía/lanzar juegos.", "PC Check: Game Bar auto-hook active."),
            Pros = T("Evita que Windows cargue la interfaz superpuesta XAML/WebView de Game Bar al jugar.", "Prevents Windows from auto-launching Game Bar overlay surfaces."),
            Contras = T("El botón central del mando ya no abrirá Game Bar automáticamente.", "Controller guide button won't auto-launch Xbox Game Bar."),
            CanApplyHkcu = true, CanRevertHkcu = true
        });

        // 11. Windows Widgets toggle (HKCU setting stops Widgets host spawning!)
        bool widOk = isWin11 ? (widgetsDa == 0) : (RegInt(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Feeds", "ShellFeedsTaskbarViewMode", 2) == 2);
        winTweaks.Add(new TweakEntry
        {
            Key = "widgets", Order = n++,
            Title = isWin11 ? T("Desactivar Widgets de Windows 11 en barra de tareas", "Disable Windows 11 Taskbar Widgets (prevents WebView2 spawn)")
                            : T("Desactivar Noticias e Intereses en barra de tareas (Win 10)", "Disable News and Interests on Windows 10 taskbar"),
            Status = widOk ? TweakStatus.Applied : TweakStatus.Pending, StatusLabel = widOk ? sApp : sPend,
            Score = 9, ImpactRank = 2, SavingsLabel = T("Moderado · 45–150 MB", "Moderate · 45–150 MB"),
            DetailText = widOk ? T("Check PC: Widgets desactivados en barra de tareas.", "PC Check: taskbar Widgets/Feeds disabled.") : T("Check PC: Widgets habilitados (generan procesos WebView2 en GPU).", "PC Check: taskbar Widgets enabled (spawns GPU WebView2 processes)."),
            Pros = T("Evita desde la raíz que Windows lance procesos web ocultos para clima/noticias.", "Stops Windows from spawning background WebView2 processes at the root."),
            Contras = T("Oculta el botón de tiempo/noticias de la esquina de la barra de tareas.", "Hides the weather/news widget icon on the taskbar."),
            CanApplyHkcu = isWin11, CanRevertHkcu = isWin11,
            ExternalUri = isWin11 ? null : "ms-settings:taskbar", ExternalLabel = T("Barra tareas", "Taskbar Settings")
        });

        // 12. Windows Search Highlights (prevents SearchHost WebView preload)
        bool shOk = (searchHl == 0);
        winTweaks.Add(new TweakEntry
        {
            Key = "searchhighlights", Order = n++,
            Title = T("Desactivar Resaltado web en Búsqueda de Windows (SearchHost)", "Disable Windows Search Highlights web content"),
            Status = shOk ? TweakStatus.Applied : TweakStatus.Pending, StatusLabel = shOk ? sApp : sPend,
            Score = 8, ImpactRank = 2, SavingsLabel = T("Moderado · 30–110 MB", "Moderate · 30–110 MB"),
            DetailText = shOk ? T("Check PC: IsDynamicSearchBoxEnabled=0 (búsqueda local ligera).", "PC Check: IsDynamicSearchBoxEnabled=0 (lightweight local search).") : T("Check PC: resaltado dinámico web activo en la barra de búsqueda.", "PC Check: dynamic web highlights active inside Windows Search."),
            Pros = T("Reduce el uso de VRAM/RAM del proceso SearchHost manteniendo la búsqueda local rápida.", "Cuts SearchHost WebView memory while keeping fast local file search intact."),
            Contras = T("Ya no muestra ilustraciones/noticias diarias en el buscador de Windows.", "Removes daily web banners from the Windows Search box."),
            CanApplyHkcu = true, CanRevertHkcu = true
        });

        // 13. DragFullWindows & MinAnimate
        bool dragOk = (dragVal == 0 && maArr[1] == 0);
        winTweaks.Add(new TweakEntry
        {
            Key = "draganim", Order = n++,
            Title = T("Desactivar contenido completo al arrastrar y animación al minimizar", "Disable DragFullWindows & minimize/maximize animations"),
            Status = dragOk ? TweakStatus.Applied : TweakStatus.Pending, StatusLabel = dragOk ? sApp : sPend,
            Score = 7, ImpactRank = 1, SavingsLabel = T("Poco · 15–40 MB", "Low · 15–40 MB"),
            DetailText = dragOk ? T("Check PC: DragFullWindows=0 y MinAnimate=0.", "PC Check: DragFullWindows=0 & MinAnimate=0.") : T("Check PC: arrastre completo y animaciones de minimizar activos.", "PC Check: live drag redraw & minimize animations active."),
            Pros = T("Evita repintados GPU continuos al mover o minimizar ventanas.", "Avoids continuous DWM window texture redraws when dragging or minimizing."),
            Contras = T("Al arrastrar una ventana solo ves su contorno hasta soltar.", "Dragging a window moves an outline until released."),
            CanApplyHkcu = true, CanRevertHkcu = true
        });

        // 14. Dynamic Win11 only: Ambient Lighting
        if (isWin11)
        {
            bool ambOk = (ambLight == 0);
            winTweaks.Add(new TweakEntry
            {
                Key = "ambientlight", Order = n++,
                Title = T("Desactivar Iluminación Dinámica nativa de Windows 11", "Disable Windows 11 native Dynamic Lighting service"),
                Status = ambOk ? TweakStatus.Applied : TweakStatus.Pending, StatusLabel = ambOk ? sApp : sPend,
                Score = 7, ImpactRank = 1, SavingsLabel = T("Poco · 10–35 MB", "Low · 10–35 MB"),
                DetailText = ambOk ? T("Check PC (Win 11): AmbientLightingEnabled=0.", "PC Check (Win 11): AmbientLightingEnabled=0.") : T("Check PC (Win 11): iluminación ambiental de Windows 11 activa.", "PC Check (Win 11): native Dynamic Lighting enabled."),
                Pros = T("Detiene muestreo de color ambiental en segundo plano si usas el software propio de tus periféricos o ninguno.", "Stops background screen color sampling if unused or handled by hardware software."),
                Contras = T("Desactiva el control RGB integrado dentro de Configuración de Windows.", "Disables Windows Settings built-in RGB control."),
                CanApplyHkcu = true, CanRevertHkcu = true
            });
        }

        // 15. Dynamic Dual-GPU only (iGPU + dGPU): UserGpuPreferences offload
        if (dualGpu)
        {
            int rules = CountIGpuOffloadEntries();
            bool igpuOk = rules > 0;
            winTweaks.Add(new TweakEntry
            {
                Key = "igpuoffload", Order = n++,
                Title = T("Enrutar apps de escritorio a la GPU integrada vía Preferencias Gráficas", "Route desktop apps to integrated GPU via Windows Graphics Preferences"),
                Status = igpuOk ? TweakStatus.Applied : TweakStatus.Pending, StatusLabel = igpuOk ? sApp : sPend,
                Score = 9, ImpactRank = 3, SavingsLabel = T("Bastante · 150–500 MB", "High · 150–500 MB"),
                DetailText = string.Format(T("Check PC (iGPU + dGPU detectadas): {0} regla(s) GpuPreference=1 activas en Registro.", "PC Check (iGPU + dGPU detected): {0} GpuPreference=1 rules configured."), rules),
                Pros = T("Asigna Chrome/Edge/Brave/Discord/Spotify a la iGPU en HKCU para que no toquen la VRAM dedicada.", "Assigns installed desktop apps to your iGPU via HKCU so they don't touch dedicated VRAM."),
                Contras = T("Las apps asignadas usarán un poco de memoria del sistema compartida con la iGPU.", "Routed apps use integrated GPU shared memory instead."),
                CanApplyHkcu = true, CanRevertHkcu = true,
                ExternalUri = "ms-settings:display-advancedgraphics", ExternalLabel = T("Config. Gráficos", "Graphics Settings")
            });
        }

        // 16. HAGS (System HKLM / Settings)
        int hagsRecScore = tightVram ? 6 : 7;
        string hagsCur = hags == 2 ? T("ON (HwSchMode=2)", "ON (HwSchMode=2)") : (hags == 1 ? T("OFF (HwSchMode=1)", "OFF (HwSchMode=1)") : T("Auto/Windows", "Windows Default"));
        winTweaks.Add(new TweakEntry
        {
            Key = "hags", Order = n++,
            Title = T("Programación GPU por Hardware (HAGS) en Configuración Gráfica", "Hardware-Accelerated GPU Scheduling (HAGS) in Windows Graphics Settings"),
            Status = TweakStatus.InfoOrSetting, StatusLabel = sSys,
            Score = hagsRecScore, ImpactRank = 2, SavingsLabel = T("Poco-Mod. · 30–180 MB", "Low-Mod · 30–180 MB"),
            DetailText = string.Format(T("Check PC: HAGS = {0}. Con <=6 GB sin Frame Gen prueba OFF; con DLSS Frame Gen requiere ON.",
                                         "PC Check: HAGS = {0}. On <=6 GB without Frame Gen, OFF can trim overhead; DLSS FG requires ON."), hagsCur),
            Pros = T("Ponerlo en OFF en GPUs justas sin FG puede reducir picos DWM; en ON desbloquea DLSS 3/4 Frame Gen.", "Setting OFF on tight non-FG GPUs can trim WDDM spikes; ON enables DLSS 3/4 Frame Gen."),
            Contras = T("Requiere reiniciar Windows cada cambio; en OFF impide activar Frame Generation.", "Requires PC reboot; turning OFF disables DLSS Frame Generation."),
            ExternalUri = "ms-settings:display-advancedgraphics", ExternalLabel = T("Abrir HAGS", "Open HAGS")
        });

        // 17. MPO (Multi-Plane Overlay)
        int mpoScore = screens > 1 ? 7 : 5;
        string mpoCur = mpo == 5 ? T("OFF (OverlayTestMode=5)", "OFF (OverlayTestMode=5)") : T("ON (Predeterminado)", "ON (Default)");
        winTweaks.Add(new TweakEntry
        {
            Key = "mpo", Order = n++,
            Title = T("Multi-Plane Overlay (MPO) en DWM (solo tocar si hay fugas/parpadeos)", "Windows DWM Multi-Plane Overlay (only disable if flicker/leaks occur)"),
            Status = TweakStatus.InfoOrSetting, StatusLabel = sSys,
            Score = mpoScore, ImpactRank = 1, SavingsLabel = T("Estab. · 20–80 MB", "Stab. · 20–80 MB"),
            DetailText = string.Format(T("Check PC: MPO = {0} ({1} pantalla(s)).", "PC Check: MPO = {0} ({1} display(s))."), mpoCur, screens),
            Pros = T("Desactivar MPO corrige parpadeos negros y fugas DWM en sistemas multimonitor o con drivers problemáticos.", "Disabling MPO resolves black-screen flicker & DWM bloat on multi-monitor/buggy setups."),
            Contras = T("Exige HKLM (Admin) + reiniciar PC; en drivers estables MPO reduce latencia de escritorio.", "Requires Admin HKLM + reboot; healthy setups benefit from keeping MPO ON."),
            ExternalUri = "ms-settings:display", ExternalLabel = T("Ver pantallas", "Display Settings")
        });

        ActualizarHeaderTweaks();
    }

    void ActualizarHeaderTweaks()
    {
        long effMb = GetEffectiveVramPoolMb();
        bool tight = gpuIsIntegrated || (effMb > 0 && effMb <= 6500);
        int screens = Screen.AllScreens.Length;
        string tierName = gpuIsIntegrated
            ? T("APU/Integrada", "APU/Integrated")
            : (effMb <= 4500 ? T("<= 4 GB (Crítica)", "<= 4 GB (Critical)")
            : (effMb <= 6500 ? T("6 GB (Ajustada)", "6 GB (Tight)")
            : (effMb <= 9000 ? T("8 GB (Media)", "8 GB (Mid)")
            : T("12+ GB (Holgada)", "12+ GB (Ample)"))));

        if (tweaksSubTab == 0)
        {
            int applied = 0, pending = 0;
            foreach (var tw in winTweaks)
            {
                if (tw.Status == TweakStatus.Applied) applied++;
                else if (tw.Status == TweakStatus.Pending) pending++;
            }
            lblTweakSummary.Text = string.Format(
                T("Mostrando los {0} ajustes detectados ({1}): {2} ya aplicados · {3} sin aplicar",
                  "Showing all {0} detected settings ({1}): {2} already applied · {3} not applied"),
                winTweaks.Count, isWin11 ? "Windows 11" : "Windows 10", applied, pending);
            lblTweakSummary.ForeColor = pending == 0 ? Emerald : (pending <= 3 ? IceBlue : Amber);
            lblTweakGpuBadge.Text = string.Format(
                T("Tu PC: {0} ({1:N0} MB VRAM) · {2} pantalla(s) · HKCU = solo ajustes de tu cuenta (sin riesgo)",
                  "Your PC: {0} ({1:N0} MB VRAM) · {2} display(s) · HKCU = your user account settings only (safe)"),
                gpuNombre, effMb, screens);
            if (btnTweakApplyAll != null)
            {
                btnTweakApplyAll.Text = pending > 0
                    ? string.Format(T("Aplicar ({0})", "Apply ({0})"), pending)
                    : T("✓ Aplicados", "✓ Applied");
                btnTweakApplyAll.Enabled = (pending > 0 && proc == null);
            }
            if (btnNewBackup != null)
            {
                btnNewBackup.Text = windowsOptimizado ? T("Copia protegida", "Protected") : T("Guardar copia", "Save backup");
                btnNewBackup.Enabled = (!windowsOptimizado && proc == null);
            }
        }
        else
        {
            lblTweakSummary.Text = string.Format(
                T("Recomendaciones dentro del juego ({0}) — no se cambian desde aquí",
                  "In-game recommendations ({0}) — cannot be changed from here"),
                tierName);
            lblTweakSummary.ForeColor = tight ? Amber : Emerald;
            lblTweakGpuBadge.Text = T("Solo guía informativa: ajústalo en las opciones gráficas del juego.",
                                      "Guide only: adjust these inside your game's graphics settings.");
        }
        ActualizarTextosEstado();
    }

    void ConstruirTweaksJuego()
    {
        gameTweaks.Clear();
        long effMb = GetEffectiveVramPoolMb();
        bool tight = gpuIsIntegrated || (effMb > 0 && effMb <= 6500);
        bool mid   = !tight && effMb <= 9000;
        string tierName = gpuIsIntegrated
            ? T("APU/Integrada", "APU/Integrated")
            : (effMb <= 4500 ? T("<= 4 GB (Crítica)", "<= 4 GB (Critical)")
            : (effMb <= 6500 ? T("6 GB (Ajustada)", "6 GB (Tight)")
            : (effMb <= 9000 ? T("8 GB (Media)", "8 GB (Mid)")
            : T("12+ GB (Holgada)", "12+ GB (Ample)"))));
        string pCrit = T("CRÍTICO", "CRITICAL");
        string pHigh = T("ALTO", "HIGH");
        string pMed  = T("MEDIO", "MEDIUM");
        string pOpt  = T("OPCIONAL", "OPTIONAL");
        int n = 1;

        gameTweaks.Add(new TweakEntry
        {
            Key = "g_res", Order = n++,
            Title = T("Resolución / Escala interna (DLSS, FSR o XeSS en Quality/Balanced)", "Render Resolution / Upscaling (DLSS, FSR or XeSS Quality/Balanced)"),
            StatusLabel = tight ? pCrit : (mid ? pHigh : pOpt),
            Score = tight ? 10 : (mid ? 9 : 7), ImpactRank = 4, SavingsLabel = T("Mucho · 500–2000 MB", "Very High · 500–2000 MB"),
            DetailText = T("Por qué: cada escalón de resolución reduce el tamaño de G-Buffer, sombras, SSR y búferes de postproceso a la vez.",
                           "Why: lowering internal render resolution shrinks G-Buffer, shadow maps, reflections & post-FX buffers simultaneously."),
            Pros = T("Máxima reducción de VRAM + gran subida de FPS manteniendo bordes nítidos con DLSS/FSR.", "Largest VRAM drop + huge FPS boost while upscalers reconstruct sharp edges."),
            Contras = T("Ligeramente menos nitidez en detalles muy finos si bajas por debajo de Quality.", "Slight shimmering/softness on distant fine details below Quality mode.")
        });
        gameTweaks.Add(new TweakEntry
        {
            Key = "g_tex", Order = n++,
            Title = T("Calidad de Texturas y Pool de Streaming (Medio o Alto en vez de Ultra)", "Texture Quality & Streaming Pool (Medium/High instead of Ultra)"),
            StatusLabel = tight ? pCrit : (mid ? pHigh : pOpt),
            Score = tight ? 10 : (mid ? 9 : 6), ImpactRank = 4, SavingsLabel = T("Mucho · 400–1800 MB", "Very High · 400–1800 MB"),
            DetailText = T("Por qué: las texturas Ultra almacenan mips 4K en GPU; si superan tu VRAM real el juego cae a RAM PCIe y pega tirones.",
                           "Why: Ultra textures keep massive mipmaps resident; exceeding physical VRAM triggers slow PCIe system-RAM spillover."),
            Pros = T("Recorta cientos/miles de MB con 0 coste de rendimiento y elimina tirones al girar cámara.", "Reclaims hundreds/thousands of MB with zero GPU compute penalty and eliminates pan stutter."),
            Contras = T("Texturas muy de cerca algo menos detalladas que Ultra.", "Up-close surface sharpness is slightly softer than Ultra.")
        });
        gameTweaks.Add(new TweakEntry
        {
            Key = "g_rt", Order = n++,
            Title = T("Ray Tracing / Path Tracing (Desactivado o solo sombras/AO en Bajo)", "Ray Tracing / Path Tracing (OFF or Lowest tier)"),
            StatusLabel = tight ? pCrit : (mid ? pHigh : pMed),
            Score = tight ? 10 : (mid ? 9 : 7), ImpactRank = 4, SavingsLabel = T("Mucho · 400–1500 MB", "Very High · 400–1500 MB"),
            DetailText = T("Por qué: el RT crea estructuras BVH y texturas de rebote duplicadas de toda la escena en VRAM.",
                           "Why: Ray Tracing duplicates scene geometry into BVH acceleration structures and denoising buffers in VRAM."),
            Pros = T("Libera una cantidad enorme de VRAM y suele dar +30–80% de FPS estables.", "Frees massive BVH/denoiser VRAM and typically yields +30–80% higher FPS."),
            Contras = T("Reflejos e iluminación usan rasterizado tradicional en lugar de trazado físico.", "Lighting and reflections revert to standard rasterized approximations.")
        });
        gameTweaks.Add(new TweakEntry
        {
            Key = "g_shad", Order = n++,
            Title = T("Calidad de Sombras y Cascadas de Sol (Medio/Alto vs Ultra)", "Shadow Quality & Sun Shadow Cascades (Medium/High vs Ultra)"),
            StatusLabel = tight ? pHigh : (mid ? pMed : pOpt),
            Score = tight ? 9 : (mid ? 8 : 6), ImpactRank = 3, SavingsLabel = T("Bastante · 150–450 MB", "High · 150–450 MB"),
            DetailText = T("Por qué: los mapas de sombras 2048/4096 px por cascada consumen enormes bloques continuos de VRAM.",
                           "Why: Ultra shadow maps allocate large multi-cascade 4K depth textures continuously on GPU."),
            Pros = T("Gran ahorro de VRAM y subida de FPS con diferencia mínima en movimiento.", "Significant VRAM savings and FPS gain with minimal visual compromise during gameplay."),
            Contras = T("Bordes de sombras muy lejanas algo más suaves.", "Distant shadow edges appear slightly softer.")
        });
        gameTweaks.Add(new TweakEntry
        {
            Key = "g_vol", Order = n++,
            Title = T("Nubes Volumétricas y Niebla Volumétrica (Bajo o Medio)", "Volumetric Clouds & Volumetric Fog (Low or Medium)"),
            StatusLabel = tight ? pHigh : (mid ? pMed : pOpt),
            Score = tight ? 9 : (mid ? 8 : 6), ImpactRank = 3, SavingsLabel = T("Bastante · 120–400 MB", "High · 120–400 MB"),
            DetailText = T("Por qué: los volúmenes 3D (vóxeles temporales de niebla/cielo) reservan texturas tridimensionales pesadas.",
                           "Why: volumetric fog/clouds allocate heavy 3D voxel froxel buffers & temporal history targets."),
            Pros = T("Ahorra mucha VRAM y tiempo de render por frame en exteriores.", "Saves substantial 3D buffer VRAM and boosts outdoor FPS cleanly."),
            Contras = T("Nubes y haces de luz atmosférica algo menos definidos de cerca.", "Atmospherics and cloud layers look slightly less crisp up close.")
        });
        gameTweaks.Add(new TweakEntry
        {
            Key = "g_fg", Order = n++,
            Title = T("Frame Generation (Desactivar si la VRAM está al 90–100%)", "Frame Generation (Disable when VRAM approaches 90–100%)"),
            StatusLabel = tight ? pHigh : pOpt,
            Score = tight ? 9 : 5, ImpactRank = 3, SavingsLabel = T("Bastante · 200–700 MB", "High · 200–700 MB"),
            DetailText = T("Por qué: los búferes ópticos y colas de frames extra de DLSS/FSR Frame Gen suben la VRAM y causan parones si rebosan.",
                           "Why: Frame Gen retains extra historical framebuffers & optical-flow targets, triggering severe stutter if VRAM overflows."),
            Pros = T("Evita saturación crítica y mejora latencia real en GPUs de 4–6 GB / APUs.", "Prevents VRAM saturation crashes/stutter and lowers input latency on 4–6 GB GPUs."),
            Contras = T("Pierdes fluidez visual interpolada cuando la GPU sí tiene VRAM libre de sobra.", "Loses extra interpolated frame smoothness on high-VRAM cards.")
        });
        gameTweaks.Add(new TweakEntry
        {
            Key = "g_refl", Order = n++,
            Title = T("Reflejos SSR / Cubemaps de alta resolución (Medio/Bajo)", "Screen-Space Reflections (SSR) & Reflection Cubemaps (Low/Med)"),
            StatusLabel = tight ? pHigh : pMed,
            Score = tight ? 8 : (mid ? 7 : 5), ImpactRank = 2, SavingsLabel = T("Moderado · 100–320 MB", "Moderate · 100–320 MB"),
            DetailText = T("Por qué: reflejos en Ultra guardan copias de escena y cubemaps de entorno a máxima resolución.",
                           "Why: Ultra reflections keep full-res reflection passes and large environment cubemap caches in GPU."),
            Pros = T("Libera VRAM constante en zonas urbanas/lluvia y sube FPS.", "Reclaims steady VRAM in wet/urban scenes and improves framerate."),
            Contras = T("Reflejos en charcos o cristales ligeramente menos nítidos.", "Puddle and glass reflections show minor grain or lower detail.")
        });
        gameTweaks.Add(new TweakEntry
        {
            Key = "g_lod", Order = n++,
            Title = T("Distancia de dibujado / Densidad de vegetación y tráfico/NPCs", "Draw Distance / Foliage, Crowd & Traffic Density"),
            StatusLabel = tight ? pHigh : pMed,
            Score = tight ? 8 : (mid ? 7 : 5), ImpactRank = 3, SavingsLabel = T("Bastante · 120–400 MB", "High · 120–400 MB"),
            DetailText = T("Por qué: cargar mallas, shaders y texturas de más entidades simultáneas dispara la VRAM y la CPU.",
                           "Why: high crowd/foliage streaming distance multiplies simultaneously resident meshes, textures and vertex buffers."),
            Pros = T("Estabiliza VRAM en ciudades densas o bosques y mejora mínimos de FPS.", "Stabilizes VRAM in dense cities/forests and raises 1% low FPS."),
            Contras = T("Objetos o NPCs lejanos aparecen un poco más cerca.", "Distant props/foliage pop-in starts slightly closer.")
        });
        gameTweaks.Add(new TweakEntry
        {
            Key = "g_aa", Order = n++,
            Title = T("Anti-Aliasing: usar TAA / DLAA / FSR Nativo en lugar de MSAA 4x/8x", "Anti-Aliasing: use TAA / DLAA / FSR instead of MSAA 4x/8x"),
            StatusLabel = mid || tight ? pMed : pOpt,
            Score = tight ? 8 : 6, ImpactRank = 2, SavingsLabel = T("Moderado · 80–350 MB", "Moderate · 80–350 MB"),
            DetailText = T("Por qué: MSAA 4x/8x multiplica literalmente los búferes de color/profundidad x4 o x8 en VRAM.",
                           "Why: MSAA 4x/8x physically multiplies color & depth framebuffer memory footprint by 4x–8x."),
            Pros = T("Ahorra muchísima memoria frente a MSAA o Render Scale > 100%.", "Saves huge framebuffer VRAM compared to MSAA or >100% resolution scaling."),
            Contras = T("TAA tradicional puede verse algo más suave (compénsalo con filtro Sharpening).", "Standard TAA is slightly softer than MSAA (easily fixed with sharpening).")
        });
        gameTweaks.Add(new TweakEntry
        {
            Key = "g_fs", Order = n++,
            Title = T("Modo Pantalla Completa Exclusiva / Optimizada + desactivar Triple Buffering pesado", "Exclusive Fullscreen Mode + avoid heavy Triple Buffering"),
            StatusLabel = pMed,
            Score = 7, ImpactRank = 2, SavingsLabel = T("Moderado · 50–180 MB", "Moderate · 50–180 MB"),
            DetailText = T("Por qué: evita mantener colas swapchain extra compartidas con el compositor DWM.",
                           "Why: minimizes duplicated DWM swapchain queues compared to unoptimized borderless configurations."),
            Pros = T("Reduce sobrecarga DWM y mejora latencia de entrada.", "Trims swapchain VRAM overhead and improves frame pacing/input lag."),
            Contras = T("Alt-Tab algo más lento en pantalla completa exclusiva clásica.", "Slightly slower Alt-Tab switching in legacy exclusive fullscreen.")
        });
        gameTweaks.Add(new TweakEntry
        {
            Key = "g_water", Order = n++,
            Title = T("Teselación, Calidad de Agua y Terreno (Medio)", "Tessellation, Water Physics & Terrain Detail (Medium)"),
            StatusLabel = tight ? pMed : pOpt,
            Score = tight ? 7 : 5, ImpactRank = 2, SavingsLabel = T("Moderado · 50–180 MB", "Moderate · 50–180 MB"),
            DetailText = T("Por qué: mapas de desplazamiento y simulación de malla añaden búferes geométricos en GPU.",
                           "Why: high tessellation factors and displacement maps allocate extra geometry buffers on GPU."),
            Pros = T("Ahorro limpio en mapas con mucha agua o relieve sin perder jugabilidad.", "Clean savings on water/terrain-heavy maps with negligible visual trade-off."),
            Contras = T("Ondas cercanas o relieve del suelo algo más plano.", "Close-up ground/water displacement is slightly flatter.")
        });
        gameTweaks.Add(new TweakEntry
        {
            Key = "g_post", Order = n++,
            Title = T("Postprocesado, Motion Blur y Profundidad de Campo (Bajo/OFF)", "Post-Processing, Motion Blur & Depth of Field (Low/OFF)"),
            StatusLabel = pOpt,
            Score = 6, ImpactRank = 1, SavingsLabel = T("Poco · 20–80 MB", "Low · 20–80 MB"),
            DetailText = T("Por qué: cada efecto de pantalla completa (DOF bokeh, bloom ultra) asigna texturas temporales HDR.",
                           "Why: heavy bokeh DOF & high-res bloom chain temporary HDR render targets across frames."),
            Pros = T("Imagen más limpia en acción y pequeño extra de VRAM libre.", "Cleaner motion clarity plus a modest extra slice of VRAM headroom."),
            Contras = T("Menos efecto cinematográfico en cinemáticas o giros rápidos.", "Less cinematic camera blur during cutscenes or fast turns.")
        });

        ActualizarHeaderTweaks();
    }

    int CompararTweaks(TweakEntry a, TweakEntry b)
    {
        int cmp = 0;
        switch (tweakSortCol)
        {
            case 0: cmp = a.Order.CompareTo(b.Order); break;
            case 1: cmp = string.Compare(a.Title, b.Title, StringComparison.CurrentCultureIgnoreCase); break;
            case 2: cmp = string.Compare(a.StatusLabel, b.StatusLabel, StringComparison.CurrentCultureIgnoreCase); break;
            case 3: cmp = a.Score.CompareTo(b.Score); if (cmp == 0) cmp = a.ImpactRank.CompareTo(b.ImpactRank); break;
            case 4: cmp = a.ImpactRank.CompareTo(b.ImpactRank); if (cmp == 0) cmp = a.Score.CompareTo(b.Score); break;
        }
        if (cmp == 0) cmp = a.Order.CompareTo(b.Order);
        return tweakSortDesc ? -cmp : cmp;
    }

    void ReconstruirTablaTweaks()
    {
        var src = tweaksSubTab == 0 ? winTweaks : gameTweaks;
        var list = new List<TweakEntry>(src);
        list.Sort(new Comparison<TweakEntry>(CompararTweaks));

        string selKey = tweaksSubTab == 0 ? selectedWinKey : selectedGameKey;
        lvTweaks.BeginUpdate();
        lvTweaks.Items.Clear();
        bool foundSel = false;
        int seqNum = 1;
        foreach (var tw in list)
        {
            var dr = new DarkRow((seqNum++).ToString()) { Tag = tw };
            dr.SubItems[0].ForeColor = TextMuted;
            dr.AddCell(tw.Title, TextMain);

            Color stCol;
            if (tweaksSubTab == 0)
            {
                stCol = tw.Status == TweakStatus.Applied ? Emerald
                      : (tw.Status == TweakStatus.Pending ? EmberHover : IceBlue);
            }
            else
            {
                stCol = tw.Score >= 9 ? EmberHover : (tw.Score >= 8 ? Amber : (tw.Score >= 7 ? IceBlue : TextSoft));
            }
            dr.AddCell(tw.StatusLabel, stCol);
            dr.AddCell(tw.Score + " / 10", tw.Score >= 9 ? Emerald : (tw.Score >= 7 ? Amber : TextSoft));
            dr.AddCell(tw.SavingsLabel, tw.ImpactRank >= 4 ? EmberHover : (tw.ImpactRank == 3 ? Amber : (tw.ImpactRank == 2 ? IceBlue : TextSoft)));

            if (tw.Key == selKey) { dr.Selected = true; foundSel = true; }
            lvTweaks.Items.Add(dr);
        }
        if (!foundSel && lvTweaks.Items.Count > 0)
        {
            var first = lvTweaks.Items[0].Tag as TweakEntry;
            if (first != null)
            {
                if (tweaksSubTab == 0) selectedWinKey = first.Key;
                else selectedGameKey = first.Key;
            }
            lvTweaks.Items[0].Selected = true;
        }
        lvTweaks.TopIndex = 0;
        lvTweaks.EndUpdate();
        AjustarColumnasTweaks();
        ActualizarInspectorTweak();
    }

    TweakEntry GetSelectedTweak()
    {
        var src = tweaksSubTab == 0 ? winTweaks : gameTweaks;
        string selKey = tweaksSubTab == 0 ? selectedWinKey : selectedGameKey;
        foreach (var tw in src) if (tw.Key == selKey) return tw;
        return src.Count > 0 ? src[0] : null;
    }

    void ActualizarInspectorTweak()
    {
        var tw = GetSelectedTweak();
        if (tw == null) return;
        lblDetailTitle.Text = tw.Title;
        lblDetailBadges.Text = string.Format(
            T("Nota Pros/Contras: {0}/10   ·   Ahorro medio: {1}   ·   Estado/Prioridad: {2}",
              "Pros/Cons Score: {0}/10   ·   Avg. Savings: {1}   ·   Status/Priority: {2}"),
            tw.Score, tw.SavingsLabel, tw.StatusLabel);
        lblDetailWhy.Text     = tw.DetailText;
        lblDetailPros.Text    = "(+) Pros: " + tw.Pros;
        lblDetailContras.Text = T("(-) Contras: ", "(-) Cons: ") + tw.Contras;

        if (tweaksSubTab == 0)
        {
            bool isApplied = (tw.Status == TweakStatus.Applied);
            btnDetailApply.Visible  = tw.CanApplyHkcu;
            btnDetailApply.Text     = isApplied ? T("✓ Aplicado", "✓ Applied") : T("Aplicar", "Apply");
            btnDetailApply.Enabled  = tw.CanApplyHkcu && !isApplied;
            btnDetailRevert.Visible = tw.CanRevertHkcu && isApplied;
            btnDetailRevert.Enabled = isApplied;
            btnDetailUri.Visible    = !tw.CanApplyHkcu && !string.IsNullOrEmpty(tw.ExternalUri);
            if (btnDetailUri.Visible) btnDetailUri.Text = tw.ExternalLabel;
        }
        else
        {
            btnDetailApply.Visible = btnDetailRevert.Visible = btnDetailUri.Visible = false;
        }
        AjustarTextoInspectorTweak();
    }

    void AjustarTextoInspectorTweak()
    {
        if (pnlTweakDetailCard == null || lblDetailWhy == null) return;
        int w = Math.Max(220, pnlTweakDetailCard.Width - 32);
        int y = 58;
        int cardBottom = Math.Max(148, pnlTweakDetailCard.Height - 6);
        using (var g = CreateGraphics())
        {
            Label[] labels = new[] { lblDetailWhy, lblDetailPros, lblDetailContras };
            for (int i = 0; i < labels.Length; i++)
            {
                var lbl = labels[i];
                Size sz = TextRenderer.MeasureText(
                    g, lbl.Text ?? "", lbl.Font,
                    new Size(w - 4, 200),
                    TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix);
                int h = Math.Min(Math.Max(18, sz.Height + 2), Math.Max(18, cardBottom - y));
                lbl.SetBounds(16, y, w, h);
                y += h + 3;
            }
        }
    }

    void EjecutarAccionTweak(bool revert)
    {
        var tw = GetSelectedTweak();
        if (tw == null) return;
        string flag = revert ? "-RevertirTweak " : "-AplicarTweak ";
        SwitchTab(0);
        Ejecutar("optimizar.ps1", flag + tw.Key);
    }

    void AbrirUriTweak()
    {
        var tw = GetSelectedTweak();
        if (tw == null || string.IsNullOrEmpty(tw.ExternalUri)) return;
        try { Process.Start(new ProcessStartInfo(tw.ExternalUri) { UseShellExecute = true }); } catch { }
    }

    bool CalcularRecomendado(AppRow row)
    {
        if (row.IsProtected) return false;
        if (prefMantener.Contains(row.Name)) return false;
        if (prefCerrar.Contains(row.Name)) return true;
        if (MantenerPorDefecto.Contains(row.Name)) return false;
        // Include real VRAM consumers (browsers, Discord, overlays, heavy GPU background apps)
        if (RecomendadosCerrar.Contains(row.Name)) return true;
        return row.VramMb >= 10.0;
    }

    string DescribirEstado(AppRow row)
    {
        if (row.IsActiveGame) return T("Protegido · Juego", "Protected · Game");
        if (row.IsProtected) return T("Protegido", "Protected");
        if (prefMantener.Contains(row.Name)) return T("Mantener", "Keep");
        if (prefCerrar.Contains(row.Name)) return T("Cerrar", "Close");
        if (MantenerPorDefecto.Contains(row.Name)) return T("Mantener", "Keep");
        if (BrowsersList.Contains(row.Name) || RecomendadosCerrar.Contains(row.Name) || row.VramMb >= 10.0)
            return (BrowsersList.Contains(row.Name) || row.IsHeavy) ? T("Recomendada (avisa)", "Recommended (confirms)") : T("Recomendada", "Recommended");
        return T("Opcional", "Optional");
    }

    void AplicarPreseleccion()
    {
        int confirmNeeded = 0;
        int checkedCnt = 0;
        foreach (var row in allLoadedRows)
        {
            row.RecommendClose = CalcularRecomendado(row);
            if (!row.IsProtected && row.RecommendClose)
            {
                checkedSet.Add(row.Name);
                checkedCnt++;
                if (BrowsersList.Contains(row.Name) || row.IsHeavy) confirmNeeded++;
            }
            else
            {
                checkedSet.Remove(row.Name);
            }
        }
        lvApps.Invalidate();
        ActualizarTextosEstado();
        SetBanner(confirmNeeded > 0
            ? string.Format(T("Seleccionadas {0} app(s) con consumo VRAM ({1} grande/navegador pedirá confirmación al optimizar).",
                              "Auto-selected {0} VRAM-using app(s) ({1} browser/heavy app will ask confirmation before closing)."), checkedCnt, confirmNeeded)
            : string.Format(T("Seleccionadas {0} app(s) automáticamente.",
                              "Auto-selected {0} app(s)."), checkedCnt), false);
    }

    void MarcarTodos(bool estado)
    {
        foreach (var item in lvApps.Items)
        {
            var row = item.Tag as AppRow;
            if (row == null || row.IsProtected) continue;
            if (estado) checkedSet.Add(row.Name);
            else checkedSet.Remove(row.Name);
        }
        lvApps.Invalidate();
        ActualizarTextosEstado();
    }

    void CargarPreferencias()
    {
        prefCerrar.Clear();
        prefMantener.Clear();
        if (!File.Exists(prefsPath)) return;
        try
        {
            string txt = File.ReadAllText(prefsPath, Encoding.UTF8);
            foreach (string line in txt.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (line.StartsWith("cerrar=", StringComparison.OrdinalIgnoreCase)) prefCerrar.Add(line.Substring(7).Trim());
                else if (line.StartsWith("mantener=", StringComparison.OrdinalIgnoreCase)) prefMantener.Add(line.Substring(9).Trim());
            }
        }
        catch { }
    }

    void GuardarPreferencias()
    {
        foreach (var row in allLoadedRows)
        {
            if (row.IsProtected) continue;
            if (checkedSet.Contains(row.Name)) { prefCerrar.Add(row.Name); prefMantener.Remove(row.Name); }
            else { prefMantener.Add(row.Name); prefCerrar.Remove(row.Name); }
            row.StatusText = DescribirEstado(row);
        }
        var sb = new StringBuilder();
        sb.AppendLine("lang=" + (string.IsNullOrEmpty(langPref) ? "auto" : langPref));
        foreach (string s in prefCerrar) sb.AppendLine("cerrar=" + s);
        foreach (string s in prefMantener) sb.AppendLine("mantener=" + s);
        File.WriteAllText(prefsPath, sb.ToString(), Encoding.UTF8);
        ReconstruirListaFiltrada(false);
        SetBanner(T("✓ Elección guardada.", "✓ Choices saved."), false);
    }

    void EjecutarOptimizar()
    {
        if (activeTab == 1)
        {
            if (tweaksSubTab == 0) Ejecutar("optimizar.ps1", "-SoloAjustes");
            return;
        }
        if (activeTab == 2)
        {
            if (sysSubTab == 2) EjecutarLimpiezaDiscoAsync();
            else if (sysSubTab == 4) ConfirmarDesinstalarBloatware();
            return;
        }
        if (activeTab != 0) return;

        var seleccionados = new List<string>();
        var confirmRows = new List<AppRow>();
        foreach (var row in allLoadedRows)
        {
            if (!row.IsProtected && checkedSet.Contains(row.Name))
            {
                seleccionados.Add(row.Name);
                if (row.IsHeavy || BrowsersList.Contains(row.Name)) confirmRows.Add(row);
            }
        }

        if (seleccionados.Count == 0 && cacheSesionActiva && !chkForzarWindows.Checked)
        {
            EjecutarLimpiarSoloRam();
            return;
        }

        if (confirmRows.Count > 0)
        {
            var sb = new StringBuilder();
            sb.AppendLine(T(
                "Vas a cerrar esta(s) aplicación(es):",
                "You are about to close these application(s):"));
            sb.AppendLine();
            foreach (var cr in confirmRows)
            {
                sb.AppendLine(string.Format("• {0}  ({1:N0} MB VRAM · {2:N0} MB RAM)", cr.Name, cr.VramMb, cr.RamMb));
            }
            sb.AppendLine();
            sb.AppendLine(T("¿De verdad quieres hacerlo? (Guarda tus pestañas o trabajo antes)",
                            "Are you sure you want to close them? (Save open tabs or work first)"));

            ShowInAppModal(
                T("Confirmar cierre", "Confirm closing apps"),
                sb.ToString().TrimEnd(),
                T("Sí, cerrarlas", "Yes, close them"),
                delegate { LanzarOptimizacion(seleccionados); },
                T("Omitir estas", "Skip these"),
                delegate
                {
                    var lightOnly = new List<string>();
                    foreach (var row in allLoadedRows)
                    {
                        if (!row.IsProtected && !row.IsHeavy && !BrowsersList.Contains(row.Name) && checkedSet.Contains(row.Name))
                            lightOnly.Add(row.Name);
                    }
                    LanzarOptimizacion(lightOnly);
                },
                T("Cancelar", "Cancel"),
                null);
            return;
        }

        LanzarOptimizacion(seleccionados);
    }

    void LanzarOptimizacion(List<string> seleccionados)
    {
        string args = seleccionados.Count == 0
            ? "-SoloAjustes"
            : "-CerrarCsv \"" + string.Join(",", seleccionados.ToArray()) + "\"";
        if (chkForzarWindows.Checked) args += " -ForzarWindows";
        Ejecutar("optimizar.ps1", args, chkDeepRam.Checked);
    }

    static bool CanTerminateProcess(int pid)
    {
        if (pid <= 4) return false;
        IntPtr h = OpenProcess(0x0001, false, pid);
        if (h != IntPtr.Zero)
        {
            CloseHandle(h);
            return true;
        }
        return false;
    }

    static bool IsRunningAsAdmin()
    {
        try
        {
            using (var id = WindowsIdentity.GetCurrent())
            {
                var principal = new WindowsPrincipal(id);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
        }
        catch { return false; }
    }

    static bool EnablePrivilege(string privName)
    {
        IntPtr token = IntPtr.Zero;
        try
        {
            if (!OpenProcessToken(GetCurrentProcess(), 0x0028, out token)) return false;
            LUID luid;
            if (!LookupPrivilegeValueW(null, privName, out luid)) return false;
            TOKEN_PRIVILEGES tp = new TOKEN_PRIVILEGES
            {
                PrivilegeCount = 1,
                Luid = luid,
                Attributes = 0x00000002
            };
            return AdjustTokenPrivileges(token, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero) && Marshal.GetLastWin32Error() == 0;
        }
        catch { return false; }
        finally
        {
            if (token != IntPtr.Zero) CloseHandle(token);
        }
    }

    HashSet<int> ObtenerPidsProtegidosParaRam()
    {
        var skip = new HashSet<int>();
        try { skip.Add(Process.GetCurrentProcess().Id); } catch { }
        if (lastExternalFgPid > 0) skip.Add(lastExternalFgPid);

        var protectedNames = new HashSet<string>(Protegidos, StringComparer.OrdinalIgnoreCase);
        foreach (string s in WinSystemNames) protectedNames.Add(s);
        foreach (var row in allLoadedRows)
        {
            if (row.IsProtected || row.IsActiveGame) protectedNames.Add(row.Name);
        }

        foreach (var p in Process.GetProcesses())
        {
            try
            {
                if (protectedNames.Contains(p.ProcessName)) skip.Add(p.Id);
            }
            catch { }
            finally { p.Dispose(); }
        }
        return skip;
    }

    static double GetSystemRamUsedMb()
    {
        try
        {
            var ms = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)) };
            if (GlobalMemoryStatusEx(ref ms))
                return (ms.ullTotalPhys - ms.ullAvailPhys) / 1048576.0;
        }
        catch { }
        return 0;
    }

    static string RunMemReductWorker(bool deepMode, HashSet<int> skipPids, bool hasActiveGame)
    {
        double ramBeforeMb = GetSystemRamUsedMb();
        int mySession = Process.GetCurrentProcess().SessionId;
        int selfPid = Process.GetCurrentProcess().Id;

        int trimmedCount = 0;
        foreach (var p in Process.GetProcesses())
        {
            try
            {
                if (p.Id == selfPid || p.Id <= 4) continue;
                if (skipPids != null && skipPids.Contains(p.Id)) continue;
                if (!deepMode && p.SessionId != mySession) continue;
                if (WinSystemNames.Contains(p.ProcessName) || Protegidos.Contains(p.ProcessName)) continue;

                IntPtr h = OpenProcess(0x1100, false, p.Id); // PROCESS_QUERY_LIMITED_INFORMATION | PROCESS_SET_QUOTA
                if (h != IntPtr.Zero)
                {
                    try
                    {
                        if (SetProcessWorkingSetSizeEx(h, new IntPtr(-1), new IntPtr(-1), 0))
                            trimmedCount++;
                    }
                    finally { CloseHandle(h); }
                }
            }
            catch { }
            finally { p.Dispose(); }
        }

        bool kernelPurged = false;
        if (deepMode && IsRunningAsAdmin())
        {
            EnablePrivilege("SeProfileSingleProcessPrivilege");
            EnablePrivilege("SeIncreaseQuotaPrivilege");

            // 1. Flush System File Cache (Mem Reduct style)
            try
            {
                var sfc = new SYSTEM_FILECACHE_INFORMATION
                {
                    MinimumWorkingSet = new UIntPtr(unchecked((ulong)-1L)),
                    MaximumWorkingSet = new UIntPtr(unchecked((ulong)-1L))
                };
                int sz = Marshal.SizeOf(typeof(SYSTEM_FILECACHE_INFORMATION));
                IntPtr ptr = Marshal.AllocHGlobal(sz);
                try
                {
                    Marshal.StructureToPtr(sfc, ptr, false);
                    if (NtSetSystemInformation(81, ptr, sz) != 0)
                        NtSetSystemInformation(21, ptr, sz);
                }
                finally { Marshal.FreeHGlobal(ptr); }
            }
            catch { }

            // 2. Purge Standby Lists via NtSetSystemInformation(SystemMemoryListInformation = 80)
            // Always use low-priority standby purge (5) first; if no active game is running, also purge full standby (4).
            try
            {
                IntPtr cmdPtr = Marshal.AllocHGlobal(4);
                try
                {
                    Marshal.WriteInt32(cmdPtr, 5); // MemoryPurgeLowPriorityStandbyList
                    if (NtSetSystemInformation(80, cmdPtr, 4) == 0) kernelPurged = true;

                    if (!hasActiveGame)
                    {
                        Marshal.WriteInt32(cmdPtr, 4); // MemoryPurgeStandbyList
                        if (NtSetSystemInformation(80, cmdPtr, 4) == 0) kernelPurged = true;
                    }
                }
                finally { Marshal.FreeHGlobal(cmdPtr); }
            }
            catch { }

            // 3. Combine identical physical pages on Win10/11 (SystemCombinePhysicalMemoryInformation = 130)
            try
            {
                int sz = Marshal.SizeOf(typeof(MEMORY_COMBINE_INFORMATION_EX));
                IntPtr ptr = Marshal.AllocHGlobal(sz);
                try
                {
                    for (int i = 0; i < sz; i++) Marshal.WriteByte(ptr, i, 0);
                    NtSetSystemInformation(130, ptr, sz);
                }
                finally { Marshal.FreeHGlobal(ptr); }
            }
            catch { }

            // 4. Registry cache reconciliation (155)
            try { NtSetSystemInformation(155, IntPtr.Zero, 0); } catch { }
        }

        Thread.Sleep(220);
        double ramAfterMb = GetSystemRamUsedMb();
        double freedMb = Math.Max(0, ramBeforeMb - ramAfterMb);
        return string.Format(CultureInfo.InvariantCulture, "{0}|{1:0}|{2:0}|{3:0}|{4}",
            trimmedCount, ramBeforeMb, ramAfterMb, freedMb, kernelPurged ? "1" : "0");
    }

    // Must run Process.Start(Verb = "runas") from UI STA thread so UAC always appears reliably
    void RunDeepRamAsync(bool wantDeep, HashSet<int> skipPids, bool hasActiveGame, bool updateBanner, Action<string> onFinished)
    {
        Process elevatedHelper = null;
        string tempOut = null;
        string startNotice = null;

        if (wantDeep && !IsRunningAsAdmin())
        {
            Escribir(T("Solicitando permisos de Administrador para limpieza profunda de RAM...",
                       "Requesting Administrator permission for deep RAM clean..."));
            tempOut = Path.Combine(Path.GetTempPath(), "vramopt_ram_" + Guid.NewGuid().ToString("N") + ".txt");
            var pidsList = new List<string>();
            if (skipPids != null) foreach (int p in skipPids) pidsList.Add(p.ToString());
            string argLine = string.Format("--ram-clean {0} \"{1}\" \"{2}\"",
                hasActiveGame ? "safe" : "deep",
                string.Join(",", pidsList.ToArray()),
                tempOut);

            string exeTarget = !string.IsNullOrEmpty(exeFilePath) && File.Exists(exeFilePath)
                ? exeFilePath
                : Process.GetCurrentProcess().MainModule.FileName;

            var psi = new ProcessStartInfo(exeTarget, argLine)
            {
                UseShellExecute = true,
                Verb = "runas",
                WorkingDirectory = carpeta,
                WindowStyle = ProcessWindowStyle.Normal,
                ErrorDialog = true,
                ErrorDialogParentHandle = IsHandleCreated ? Handle : IntPtr.Zero
            };
            try
            {
                elevatedHelper = Process.Start(psi);
            }
            catch (Win32Exception ex)
            {
                startNotice = ex.NativeErrorCode == 1223
                    ? T("Permiso de Administrador cancelado: se aplicó solo la limpieza segura.", "Admin prompt canceled: applied safe RAM trim only.")
                    : T("No se pudo elevar a Administrador: ", "Could not elevate to Administrator: ") + ex.Message;
            }
            catch (Exception ex)
            {
                startNotice = T("Error al solicitar Administrador: ", "Elevation error: ") + ex.Message;
            }
        }
        else if (wantDeep && IsRunningAsAdmin())
        {
            Escribir(T("Permisos de Administrador activos: ejecutando limpieza profunda de RAM...",
                       "Administrator privileges active: running deep RAM clean..."));
        }

        ThreadPool.QueueUserWorkItem(delegate
        {
            string resLine = null;
            try
            {
                if (elevatedHelper != null)
                {
                    try { elevatedHelper.WaitForExit(18000); }
                    finally { elevatedHelper.Dispose(); }

                    if (!string.IsNullOrEmpty(tempOut) && File.Exists(tempOut))
                    {
                        resLine = File.ReadAllText(tempOut, Encoding.UTF8).Trim();
                        try { File.Delete(tempOut); } catch { }
                    }
                }

                if (string.IsNullOrEmpty(resLine))
                    resLine = RunMemReductWorker(wantDeep && IsRunningAsAdmin(), skipPids, hasActiveGame);
            }
            catch { }

            try
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke((Action)(() =>
                    {
                        if (!string.IsNullOrEmpty(startNotice)) Escribir(startNotice);
                        if (!string.IsNullOrEmpty(resLine)) MostrarResultadoLimpiezaRam(resLine, updateBanner);
                        if (onFinished != null) onFinished(resLine);
                    }));
                }
            }
            catch { }
        });
    }

    void EjecutarLimpiarSoloRam()
    {
        Ocupado(true);
        lastRunLog.Clear();
        consoleHasRealOutput = true;
        if (txtLiveConsole != null) { txtLiveConsole.ForeColor = TextSoft; txtLiveConsole.Clear(); }
        bool wantDeep = chkDeepRam.Checked;
        SetBanner(wantDeep
            ? T("Limpiando RAM y caché de Windows (sin cerrar apps)...", "Cleaning RAM & Windows standby cache (keeping apps)...")
            : T("Limpiando RAM de forma segura (sin cerrar apps)...", "Safely cleaning RAM (keeping all apps open)..."), false);

        var skipPids = ObtenerPidsProtegidosParaRam();
        bool hasActiveGame = protectedVramMb >= 500;
        RunDeepRamAsync(wantDeep, skipPids, hasActiveGame, true, delegate
        {
            Ocupado(false);
            ActualizarEstado();
            SolicitarRefrescoAsync(false, false);
        });
    }

    void MostrarResultadoLimpiezaRam(string resultLine, bool updateBanner)
    {
        if (string.IsNullOrEmpty(resultLine))
        {
            SetBanner(T("No se pudo leer el resultado de la limpieza de RAM.", "Could not read RAM cleanup result."), false);
            return;
        }
        string[] parts = resultLine.Split('|');
        if (parts.Length >= 5)
        {
            string cnt = parts[0], before = parts[1], after = parts[2], freed = parts[3];
            bool kernel = parts[4] == "1";
            string msg = string.Format(
                T("✓ RAM: {0} -> {1} MB ({2} MB liberados · {3} procesos recortados sin cerrar{4})",
                  "✓ RAM: {0} -> {1} MB ({2} MB freed · {3} processes trimmed{4})"),
                before, after, freed, cnt,
                kernel ? T(" + caché Windows", " + Windows cache") : "");
            Escribir(msg);
            if (updateBanner) SetBanner(msg, true);
        }
    }

    string ObtenerBootId()
    {
        try
        {
            var searcher = new ManagementObjectSearcher("SELECT LastBootUpTime FROM Win32_OperatingSystem");
            foreach (ManagementObject obj in searcher.Get())
            {
                object raw = obj["LastBootUpTime"];
                if (raw != null)
                    return ManagementDateTimeConverter.ToDateTime(raw.ToString()).ToString("s");
            }
        }
        catch { }
        return "";
    }

    string CalcularSha256Actual()
    {
        try
        {
            using (var sha = SHA256.Create())
            using (var fs = File.OpenRead(exeFilePath))
            {
                byte[] hash = sha.ComputeHash(fs);
                var sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
        catch { return T("no-disponible", "unavailable"); }
    }

    void ActualizarEstado()
    {
        windowsOptimizado = false;
        cacheSesionActiva = false;
        try
        {
            object fx = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", null);
            object tr = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", null);
            object wp = Registry.GetValue(@"HKEY_CURRENT_USER\Control Panel\Desktop", "WallPaper", null);
            windowsOptimizado = fx is int && (int)fx == 3 && tr is int && (int)tr == 0 && wp is string && ((string)wp).Length == 0;

            if (File.Exists(sesionPath))
            {
                string raw = File.ReadAllText(sesionPath, Encoding.UTF8);
                bool optFlag = Regex.IsMatch(raw, "\"optimizadoEnSesion\"\\s*:\\s*true", RegexOptions.IgnoreCase);
                var mBoot = Regex.Match(raw, "\"bootId\"\\s*:\\s*\"([^\"]+)\"");
                if (optFlag && mBoot.Success && (string.IsNullOrEmpty(currentBootId) || mBoot.Groups[1].Value == currentBootId))
                    cacheSesionActiva = windowsOptimizado;
            }
        }
        catch { }
        ActualizarTextosEstado();
    }

    int ContarAppsMarcadas()
    {
        int cnt = 0;
        foreach (var row in allLoadedRows)
        {
            if (!row.IsProtected && checkedSet.Contains(row.Name)) cnt++;
        }
        return cnt;
    }

    int ContarTweaksPendientes()
    {
        int pending = 0;
        foreach (var tw in winTweaks)
        {
            if (tw.Status == TweakStatus.Pending && tw.CanApplyHkcu) pending++;
        }
        return pending;
    }

    bool HayRecomendadasSinMarcar()
    {
        foreach (var row in allLoadedRows)
        {
            if (!row.IsProtected && row.RecommendClose && !checkedSet.Contains(row.Name)) return true;
        }
        return false;
    }

    void ActualizarTextosEstado()
    {
        int selCount = ContarAppsMarcadas();
        if (cacheSesionActiva)
        {
            lblTopStatusText.Text = T("Windows optimizado", "Windows optimized");
            lblTopStatusDot.ForeColor = Emerald;
        }
        else if (windowsOptimizado)
        {
            lblTopStatusText.Text = T("Windows ligero", "Windows light");
            lblTopStatusDot.ForeColor = IceBlue;
        }
        else
        {
            lblTopStatusText.Text = T("Windows normal", "Default Windows");
            lblTopStatusDot.ForeColor = TextMuted;
        }

        // Dynamic Optimizer card buttons
        if (btnNada != null)
        {
            btnNada.Text = selCount > 0 ? string.Format(T("Desmarcar ({0})", "Clear ({0})"), selCount) : T("Desmarcar", "Clear");
            btnNada.Enabled = (selCount > 0 && proc == null);
        }
        if (btnPreseleccion != null)
        {
            bool moreRec = HayRecomendadasSinMarcar();
            btnPreseleccion.Text = moreRec || selCount == 0
                ? T("Seleccionar automáticamente", "Auto-select")
                : T("✓ Auto seleccionadas", "✓ Auto selected");
            btnPreseleccion.Enabled = (allLoadedRows.Count > 0 && (moreRec || selCount == 0) && proc == null);
        }
        if (btnGuardarPrefs != null)
            btnGuardarPrefs.Enabled = (allLoadedRows.Count > 0 && proc == null);
        if (btnRestaurar != null)
        {
            bool canRestore = windowsOptimizado || File.Exists(Path.Combine(carpeta, "ajustes-originales.json"));
            btnRestaurar.Text = windowsOptimizado
                ? T("Restaurar Windows (fondo y efectos)", "Restore Windows (wallpaper & FX)")
                : (canRestore ? T("Restaurar copia original", "Restore original backup") : T("Restaurar Windows (sin cambios)", "Restore Windows (unchanged)"));
            btnRestaurar.Enabled = (canRestore && proc == null);
        }
        if (btnLimpiarRam != null)
        {
            btnLimpiarRam.Text = (chkDeepRam != null && chkDeepRam.Checked)
                ? T("Limpiar solo RAM (profundo · pide Admin)", "Clean RAM only (deep · Admin)")
                : T("Limpiar solo RAM (sin cerrar apps)", "Clean RAM only (keep apps)");
        }
        if (btnCopySha != null)
            btnCopySha.Enabled = (!string.IsNullOrEmpty(exeSha256) && exeSha256 != "--");

        // Dynamic context-aware bottom footer primary button (shown only when relevant)
        bool showFooterBtn = true;
        if (activeTab == 0)
        {
            if (cacheSesionActiva)
            {
                if (selCount > 0)
                {
                    btnOptimizar.Text = chkForzarWindows.Checked
                        ? string.Format(T("▶  OPTIMIZAR ({0} APPS + WIN + RAM)", "▶  OPTIMIZE ({0} APPS + WIN + RAM)"), selCount)
                        : string.Format(T("▶  CERRAR {0} APP(S) + LIMPIAR RAM", "▶  CLOSE {0} APP(S) + CLEAN RAM"), selCount);
                }
                else
                {
                    btnOptimizar.Text = chkForzarWindows.Checked
                        ? T("▶  REAPLICAR WINDOWS + RAM", "▶  REAPPLY WINDOWS + RAM")
                        : T("▶  LIMPIAR SOLO RAM", "▶  CLEAN RAM ONLY");
                }
            }
            else
            {
                btnOptimizar.Text = selCount > 0
                    ? string.Format(T("▶  OPTIMIZAR ({0} APPS + VRAM + RAM)", "▶  OPTIMIZE ({0} APPS + VRAM + RAM)"), selCount)
                    : T("▶  OPTIMIZAR WINDOWS + RAM", "▶  OPTIMIZE WINDOWS + RAM");
            }
        }
        else if (activeTab == 1)
        {
            int pendingHkcu = ContarTweaksPendientes();
            if (tweaksSubTab == 0 && pendingHkcu > 0)
                btnOptimizar.Text = string.Format(T("▶  APLICAR {0} AJUSTE(S) HKCU", "▶  APPLY {0} HKCU TWEAK(S)"), pendingHkcu);
            else
                showFooterBtn = false;
        }
        else if (activeTab == 2)
        {
            if (sysSubTab == 2 && cleanCheckedSet.Count > 0)
            {
                long selBytes = 0;
                foreach (var it in sysCleanRows) { if (cleanCheckedSet.Contains(it.Id)) selBytes += it.SizeBytes; }
                btnOptimizar.Text = selBytes > 0
                    ? string.Format(T("▶  LIMPIAR CACHÉ ({0})", "▶  CLEAN CACHE ({0})"), FormatearBytes(selBytes))
                    : string.Format(T("▶  LIMPIAR {0} CATEGORÍA(S)", "▶  CLEAN {0} ITEM(S)"), cleanCheckedSet.Count);
            }
            else if (sysSubTab == 4 && bloatCheckedSet.Count > 0)
            {
                btnOptimizar.Text = string.Format(T("▶  QUITAR {0} APP(S) UWP", "▶  REMOVE {0} UWP APP(S)"), bloatCheckedSet.Count);
            }
            else
            {
                showFooterBtn = false;
            }
        }
        else
        {
            showFooterBtn = false;
        }

        btnOptimizar.Visible = showFooterBtn;

        // Snug top status pill width & dynamic footer execute button width
        int tw = TextRenderer.MeasureText(lblTopStatusText.Text, lblTopStatusText.Font).Width;
        pnlTopStatusPill.Width = Math.Max(110, tw + 34);
        if (btnWinMin != null && btnWinMin.Left > 0)
        {
            pnlTopStatusPill.Location = new Point(Math.Max(navSec.Right + 66, btnWinMin.Left - pnlTopStatusPill.Width - 10), 13);
            if (btnLangGlobe != null) btnLangGlobe.Location = new Point(pnlTopStatusPill.Left - btnLangGlobe.Width - 6, 13);
        }

        if (showFooterBtn)
        {
            int bw = Math.Max(205, TextRenderer.MeasureText(btnOptimizar.Text, btnOptimizar.Font).Width + 34);
            btnOptimizar.Width = bw;
            if (pnlFooter != null && pnlFooter.Width > 0)
            {
                btnOptimizar.Location = new Point(pnlFooter.Width - bw - 18, 9);
                lblFooterStatus.SetBounds(250, 17, Math.Max(120, btnOptimizar.Left - 268), 20);
            }
        }
        else if (pnlFooter != null && pnlFooter.Width > 0)
        {
            lblFooterStatus.SetBounds(250, 17, Math.Max(140, pnlFooter.Width - 268), 20);
        }
    }

    void Ejecutar(string script, string args)
    {
        Ejecutar(script, args, false);
    }

    void Ejecutar(string script, string args, bool runDeepRamAfter)
    {
        string ruta = Path.Combine(carpeta, script);
        if (!File.Exists(ruta))
        {
            ShowInAppNotice(
                T("Archivo no encontrado", "File missing"),
                T("No encuentro ", "Cannot find ") + script + T(" junto a este programa:\n", " next to this app:\n") + carpeta);
            return;
        }
        Ocupado(true);
        lastRunLog.Clear();
        consoleHasRealOutput = true;
        if (txtLiveConsole != null) { txtLiveConsole.ForeColor = TextSoft; txtLiveConsole.Clear(); }

        string msg = script == "restaurar.ps1"
            ? T("Restaurando ajustes originales de Windows...", "Restoring original Windows settings...")
            : (args.Contains("-AplicarTweak") || args.Contains("-RevertirTweak")
                ? T("Aplicando ajuste en tu cuenta de Windows (HKCU)...", "Updating your Windows user setting (HKCU)...")
                : T("Optimizando VRAM, RAM y aplicaciones seleccionadas...", "Optimizing VRAM, RAM & selected apps..."));
        SetBanner(msg, false);

        var oem = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
        var psi = new ProcessStartInfo("powershell.exe",
            "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + ruta + "\" " + args)
        {
            UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = carpeta,
            RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = oem, StandardErrorEncoding = oem
        };
        proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
        proc.OutputDataReceived += (s, e) => { if (e.Data != null) BeginInvoke((Action)(() => Escribir(e.Data))); };
        proc.ErrorDataReceived  += (s, e) => { if (e.Data != null) BeginInvoke((Action)(() => Escribir(e.Data))); };
        proc.Exited += delegate
        {
            BeginInvoke((Action)(() =>
            {
                int exitCode = proc.ExitCode;
                proc.WaitForExit();
                proc.Dispose(); proc = null;

                if (exitCode == 0 && runDeepRamAfter && script == "optimizar.ps1")
                {
                    SetBanner(T("Aplicando limpieza profunda de caché de Windows en RAM...",
                                "Running deep Windows RAM standby cache clean..."), false);
                    var skipPids = ObtenerPidsProtegidosParaRam();
                    bool hasActiveGame = protectedVramMb >= 500;
                    RunDeepRamAsync(true, skipPids, hasActiveGame, false, delegate
                    {
                        FinalizarEjecucionBanner(exitCode);
                    });
                    return;
                }

                FinalizarEjecucionBanner(exitCode);
            }));
        };
        try
        {
            proc.Start();
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();
        }
        catch (Exception ex)
        {
            SetBanner(T("No se pudo iniciar PowerShell: ", "Could not start PowerShell: ") + ex.Message, false);
            proc = null;
            Ocupado(false);
        }
    }

    void FinalizarEjecucionBanner(int exitCode)
    {
        if (exitCode != 0)
        {
            SetBanner(string.Format(T("Terminado con avisos (código {0}). Pulsa 'Ver detalle'.", "Finished with warnings (code {0}). Click 'Details'."), exitCode), true);
        }
        else
        {
            string summary = "";
            for (int i = lastRunLog.Count - 1; i >= 0; i--)
            {
                string line = lastRunLog[i];
                if (line.IndexOf("VRAM antes", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    line.IndexOf("VRAM before", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    line.IndexOf("RAM antes", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    line.IndexOf("RAM before", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    line.IndexOf("RAM:", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    line.IndexOf("restaurado", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    line.IndexOf("restored", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    line.IndexOf("revert", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    line.IndexOf("aplicado", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    line.IndexOf("applied", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (summary.Length == 0) summary = line;
                    else if (summary.Length + line.Length < 110) summary = line + "  ·  " + summary;
                }
            }
            if (string.IsNullOrEmpty(summary) && lastRunLog.Count > 0)
                summary = lastRunLog[lastRunLog.Count - 1];
            SetBanner(string.IsNullOrEmpty(summary) ? T("✓ Listo.", "✓ Done.") : ("✓ " + summary), true);
        }
        Ocupado(false);
        ActualizarEstado();
        SolicitarRefrescoAsync(false, false);
        RecalcularTweaksDinamicos();
    }

    void Ocupado(bool si)
    {
        btnOptimizar.Enabled = btnLimpiarRam.Enabled = btnRestaurar.Enabled = btnPreseleccion.Enabled =
            btnNada.Enabled = btnGuardarPrefs.Enabled = btnRefrescar.Enabled = btnExtraInfo.Enabled =
            chkDeepRam.Enabled = chkForzarWindows.Enabled = navOpt.Enabled = navTweaks.Enabled = navSys.Enabled = navSec.Enabled = !si;
        UseWaitCursor = si;
        if (si)
        {
            lblTopStatusText.Text = T("Ejecutando...", "Working...");
            lblTopStatusDot.ForeColor = Amber;
        }
    }

    void Escribir(string linea)
    {
        if (string.IsNullOrEmpty(linea)) return;
        lastRunLog.Add(linea);
        if (txtLiveConsole != null && !txtLiveConsole.IsDisposed)
        {
            if (!consoleHasRealOutput)
            {
                consoleHasRealOutput = true;
                txtLiveConsole.Clear();
                txtLiveConsole.ForeColor = TextSoft;
            }
            txtLiveConsole.AppendText(linea + Environment.NewLine);
            if (lblFooterStatus != null) lblFooterStatus.Text = linea;
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, string lParam);
    void SetCueBanner(TextBox tb, string hint)
    {
        tb.HandleCreated += delegate { try { SendMessage(tb.Handle, 0x1501, 1, hint); } catch { } };
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (proc != null)
        {
            e.Cancel = true;
            ShowInAppNotice(
                T("Tarea en curso", "Task running"),
                T("Espera un segundo a que termine la optimización actual antes de cerrar.",
                  "Please wait a moment for the current optimization task to finish."));
            return;
        }
        if (liveTimer != null) { liveTimer.Stop(); liveTimer.Dispose(); liveTimer = null; }
        if (animTimer != null) { animTimer.Stop(); animTimer.Dispose(); animTimer = null; }
        RestaurarTimerResolucion();
        RestaurarEcoQosTodos();
        if (privateMemBuf != IntPtr.Zero) { Marshal.FreeHGlobal(privateMemBuf); privateMemBuf = IntPtr.Zero; }
        if (pdhSharedMem != IntPtr.Zero) { Marshal.FreeHGlobal(pdhSharedMem); pdhSharedMem = IntPtr.Zero; }
        ClosePdhQueries();
        base.OnFormClosing(e);
    }

    static void CaptureFormPng(VramOptimizerForm form, string outPath)
    {
        Application.DoEvents();
        using (var bmp = new Bitmap(form.Width, form.Height))
        {
            form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
            if (form.pnlModalOverlay != null && form.pnlModalOverlay.Visible)
            {
                using (var mbmp = new Bitmap(form.pnlModalOverlay.Width, form.pnlModalOverlay.Height))
                using (var g = Graphics.FromImage(bmp))
                {
                    form.pnlModalOverlay.DrawToBitmap(mbmp, new Rectangle(0, 0, mbmp.Width, mbmp.Height));
                    g.DrawImageUnscaled(mbmp, form.pnlMainHost.Location);
                }
            }
            bmp.Save(outPath, System.Drawing.Imaging.ImageFormat.Png);
        }
    }

    [STAThread]
    static void Main(string[] args)
    {
        if (args != null && args.Length > 0 && string.Equals(args[0], "--ram-clean", StringComparison.OrdinalIgnoreCase))
        {
            string mode = args.Length > 1 ? args[1] : "deep";
            string skipCsv = args.Length > 2 ? args[2] : "";
            string outPath = args.Length > 3 ? args[3] : "";
            var skip = new HashSet<int>();
            foreach (string part in skipCsv.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int pidVal;
                if (int.TryParse(part.Trim(), out pidVal)) skip.Add(pidVal);
            }
            bool hasGame = string.Equals(mode, "safe", StringComparison.OrdinalIgnoreCase);
            string summary = RunMemReductWorker(true, skip, hasGame);
            if (!string.IsNullOrEmpty(outPath))
            {
                try { File.WriteAllText(outPath, summary, Encoding.UTF8); } catch { }
            }
            return;
        }

        if (args != null && args.Length > 0 && string.Equals(args[0], "--sys-action", StringComparison.OrdinalIgnoreCase))
        {
            string act = args.Length > 1 ? args[1] : "";
            string arg = args.Length > 2 ? args[2] : "";
            string outPath = args.Length > 3 ? args[3] : "";
            string res = EjecutarSysActionWorker(act, arg);
            if (!string.IsNullOrEmpty(outPath))
            {
                try { File.WriteAllText(outPath, res, Encoding.UTF8); } catch { }
            }
            return;
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        do
        {
            reopenForLanguage = false;
            var f = new VramOptimizerForm();
            if (args != null && args.Length > 0 && string.Equals(args[0], "--check", StringComparison.OrdinalIgnoreCase))
            {
                f.Show();
                f.CargarProgramasSync(true);
                f.RecalcularTweaksDinamicos();
                Application.DoEvents();
                f.SwitchTab(1); f.DetenerMicroAnimacion(); Application.DoEvents();
                f.SwitchTweaksSubTab(1); f.DetenerMicroAnimacion(); Application.DoEvents();
                f.SwitchTweaksSubTab(0); f.DetenerMicroAnimacion(); Application.DoEvents();
                f.SwitchTab(2); f.DetenerMicroAnimacion(); Application.DoEvents();
                f.SwitchSysSubTab(1); f.DetenerMicroAnimacion(); Application.DoEvents();
                f.SwitchSysSubTab(2); f.DetenerMicroAnimacion(); Application.DoEvents();
                f.SwitchSysSubTab(3); f.DetenerMicroAnimacion(); Application.DoEvents();
                f.SwitchSysSubTab(4); f.DetenerMicroAnimacion(); Application.DoEvents();
                f.SwitchSysSubTab(0); f.DetenerMicroAnimacion(); Application.DoEvents();
                f.SwitchTab(3); f.DetenerMicroAnimacion(); Application.DoEvents();
                f.SwitchTab(0); f.DetenerMicroAnimacion(); Application.DoEvents();
                f.Close();
                return;
            }
            if (args != null && args.Length > 1 && string.Equals(args[0], "--verify-shots", StringComparison.OrdinalIgnoreCase))
            {
                string dir = args[1];
                Directory.CreateDirectory(dir);
                f.StartPosition = FormStartPosition.Manual;
                f.Location = new Point(40, 40);
                f.Show();
                f.CargarProgramasSync(true);
                f.RecalcularTweaksDinamicos();
                f.DetenerMicroAnimacion();
                CaptureFormPng(f, Path.Combine(dir, "shot_1_opt.png"));

                f.MostrarInfoExtraDialog();
                f.DetenerMicroAnimacion();
                CaptureFormPng(f, Path.Combine(dir, "shot_2_how.png"));
                f.CloseInAppModal();

                f.allLoadedRows.Add(new AppRow { Name = "brave", Display = "brave (Test)", VramMb = 180, RamMb = 620, Count = 12, IsHeavy = true });
                f.checkedSet.Add("brave");
                f.EjecutarOptimizar();
                f.DetenerMicroAnimacion();
                CaptureFormPng(f, Path.Combine(dir, "shot_confirm.png"));
                f.CloseInAppModal();

                f.SwitchTab(1);
                f.DetenerMicroAnimacion();
                CaptureFormPng(f, Path.Combine(dir, "shot_3_tweaks_win.png"));

                f.SwitchTweaksSubTab(1);
                f.DetenerMicroAnimacion();
                CaptureFormPng(f, Path.Combine(dir, "shot_4_tweaks_game.png"));

                f.SwitchTab(2);
                f.DetenerMicroAnimacion();
                Thread.Sleep(250); Application.DoEvents();
                CaptureFormPng(f, Path.Combine(dir, "shot_5_sys_perf.png"));

                f.SwitchSysSubTab(1);
                f.DetenerMicroAnimacion();
                Thread.Sleep(250); Application.DoEvents();
                CaptureFormPng(f, Path.Combine(dir, "shot_5_sys_vram.png"));

                f.SwitchSysSubTab(2);
                f.DetenerMicroAnimacion();
                Thread.Sleep(450); Application.DoEvents();
                CaptureFormPng(f, Path.Combine(dir, "shot_5_sys_clean.png"));

                f.SwitchSysSubTab(3);
                f.DetenerMicroAnimacion();
                Thread.Sleep(250); Application.DoEvents();
                CaptureFormPng(f, Path.Combine(dir, "shot_5_sys_net.png"));

                f.SwitchSysSubTab(4);
                f.DetenerMicroAnimacion();
                Thread.Sleep(450); Application.DoEvents();
                CaptureFormPng(f, Path.Combine(dir, "shot_5_sys_priv.png"));

                f.SwitchTab(3);
                f.DetenerMicroAnimacion();
                CaptureFormPng(f, Path.Combine(dir, "shot_6_sec.png"));

                f.SwitchTab(2);
                f.Size = f.MinimumSize;
                f.DetenerMicroAnimacion();
                CaptureFormPng(f, Path.Combine(dir, "shot_min_sys.png"));

                f.SwitchTab(0);
                f.Size = f.MinimumSize;
                f.DetenerMicroAnimacion();
                CaptureFormPng(f, Path.Combine(dir, "shot_min_opt.png"));

                f.Close();
                return;
            }
            Application.Run(f);
        } while (reopenForLanguage);
    }
}
