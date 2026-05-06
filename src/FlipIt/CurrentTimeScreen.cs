﻿using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ScreenSaver
{
    internal class CurrentTimeScreen : TimeScreen
    {
        private readonly bool _display24HourTime;
        private readonly bool _isPreviewMode;
        private readonly bool _showSeconds = false;

        // Replaced SplitWidth constant with dynamic thickness
        private readonly int _lineThickness;
        private readonly int _textScale;
        
        private const double BoxSeparationPercent = 0.09; // ie. 5%

        private Font _largeFont;
        private Font _smallFont;

        // Multiply the base font size by our textScale percentage
        private Font LargeFont => _largeFont ?? (_largeFont = new Font(FontFamily, (_boxSize.Percent(85) * _textScale) / 100f, FontStyle.Bold, GraphicsUnit.Pixel));
        private Font SmallFont => _smallFont ?? (_smallFont = new Font(FontFamily, _boxSize.Percent(9), FontStyle.Bold, GraphicsUnit.Pixel));

        private readonly Brush _fontBrush = new SolidBrush(Color.FromArgb(255, 183, 183, 183));
        private readonly Pen _splitPen;

        private readonly int _boxSize;
        private readonly int _separatorWidth;
        private readonly int _startingX;
        private readonly int _startingY;

        private const bool DrawGuideLines = false;

        // Added textScale and lineThickness parameters with default fallbacks
        public CurrentTimeScreen(Form form, bool display24HourTime, bool isPreviewMode, int scalePercent, int textScale = 100, int lineThickness = 4)
        {
            _display24HourTime = display24HourTime;
            _isPreviewMode = isPreviewMode;
            _form = form;
            
            _textScale = textScale;
            _lineThickness = lineThickness;
            
            // Initialize the pen with our custom thickness
            _splitPen = new Pen(Color.Black, _lineThickness);
            
            // The border is between 5% and 30% of the screen
            //  * A scale of 0 = 5% 
            //  * A scale of 100 = 30%
            var borderPercent = (100 - scalePercent) / 4 + 1;
            
            var boxSizeWidth = CalcBoxSize(form.Width, borderPercent, 2);
            var boxSizeHeight = CalcBoxSize(form.Height, borderPercent, 1);
            
            _boxSize = Math.Min(boxSizeWidth, boxSizeHeight);
            _separatorWidth = Convert.ToInt32(_boxSize * BoxSeparationPercent);

            _startingX = CalcOffset(form.Width, 2, _boxSize, _separatorWidth);
            _startingY = CalcOffset(form.Height, 1, _boxSize, 0);
        }

        private int CalcBoxSize(int total, int borderPercent, int boxCount)
        {
            var borderSize = total.Percent(borderPercent);
            var remainingSpace = total - (borderSize * 2);
            var parts = (1 + BoxSeparationPercent) * boxCount - BoxSeparationPercent;
            return Convert.ToInt32(remainingSpace / parts);
        }

        private int CalcOffset(int total, int boxCount, int boxSize, int seperatorSize )
        {
            var sizeOfAllBoxes = (boxSize + seperatorSize) * boxCount - seperatorSize;
            return (total - sizeOfAllBoxes) / 2;
        }
        
        protected override byte[] GetFontResource()
        {
            return Properties.Resources.HelveticaLTStd_BoldCond;
        }
        
        internal override void Draw()
        {
            var boxRect = new Rectangle(_startingX, _startingY, _boxSize, _boxSize);

            if (!_display24HourTime)
            {
                var pm = SystemTime.Now.Hour >= 12;
                DrawIt(boxRect, SystemTime.Now.ToString("%h"), pm ? null : "AM", pm ? "PM" : null); // The % avoids a FormatException https://msdn.microsoft.com/en-us/library/8kb3ddd4(v=vs.110).aspx#UsingSingleSpecifiers
            }
            else
            {
                DrawIt(boxRect, SystemTime.Now.ToString("HH"));
            }

            boxRect.X += _boxSize + _separatorWidth;
            DrawIt(boxRect, SystemTime.Now.ToString("mm"));

            if (_showSeconds)
            {
                boxRect.X += _boxSize + _separatorWidth;
                DrawIt(boxRect, SystemTime.Now.ToString("ss"));
            }
        }

        private void DrawIt(Rectangle rect, string s, string topString = null, string bottomString = null)
        {
            DrawBox(rect);
            DrawTextInRect(rect, s, topString, bottomString);
        }
        
        private void DrawBox(Rectangle rect)
        {
            var radius = rect.Width / 10;
            using (var path = RoundedRectangle.Create(rect, radius))
            using (var brush = new LinearGradientBrush(rect,
                BackColorTop,
                BackColorBottom, LinearGradientMode.Vertical))
            {
                Gfx.FillPath(brush, path);
            }
        }
        
       private void DrawTextInRect(Rectangle rect, string s, string topString = null, string bottomString = null)
        {
            var diff = rect.Width / 10;
            
            // Some hacky adjustments to center the text in the box
            var xOffset = rect.Width.Percent(1);
            var yOffset = rect.Height.Percent(4);
            
            // Trick GDI+ by creating a massive bounding box. 
            // Expanding equally in all directions keeps the text perfectly centered
            // while giving it unlimited room to render without getting clipped.
            var expand = rect.Height; 
            
            var textRect = new Rectangle(
                rect.Left - expand + xOffset, 
                rect.Y - expand + yOffset, 
                rect.Width + (expand * 2), 
                rect.Height + (expand * 2)
            );

            // if (DrawGuideLines)
            // {
            //     Gfx.DrawRectangle(Pens.Red, textRect);
            // }
            
            // Draw the text
           // Draw the text
            var stringFormat = new StringFormat
            {
                Alignment = StringAlignment.Center, 
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip
            };

            // If it's a 2-digit number, we split it and force the numbers closer together
            if (s.Length == 2)
            {
                // This controls how much we squish them together. 
                // 3% of the box width is a good Fliqlo-style overlap. Increase this to squish more!
                var squish = (int)(rect.Width * 0.19); 

                var formatLeft = new StringFormat(stringFormat) { Alignment = StringAlignment.Far };
                var formatRight = new StringFormat(stringFormat) { Alignment = StringAlignment.Near };

                // Draw left digit pushed right past the center
                var rectLeft = new Rectangle(textRect.X, textRect.Y, (textRect.Width / 2) + squish, textRect.Height);
                Gfx.DrawString(s[0].ToString(), LargeFont, _fontBrush, rectLeft, formatLeft);

                // Draw right digit pushed left past the center
                var rectRight = new Rectangle(textRect.X + (textRect.Width / 2) - squish, textRect.Y, (textRect.Width / 2) + squish, textRect.Height);
                Gfx.DrawString(s[1].ToString(), LargeFont, _fontBrush, rectRight, formatRight);
            }
            else
            {
                // For single digits (like 1-9 in 12hr format), draw it normally
                Gfx.DrawString(s, LargeFont, _fontBrush, textRect, stringFormat);
            }

            if (topString != null)
            {
                var leftOffset = diff / 2;
                Gfx.DrawString(topString, SmallFont, _fontBrush, rect.X + leftOffset, rect.Y + diff);
            }
            if (bottomString != null)
            {
                var leftOffset = diff / 2;
                Gfx.DrawString(bottomString, SmallFont, _fontBrush, rect.X + leftOffset, rect.Bottom - diff - SmallFont.Height);
            }

            // Horizontal dividing line
            if (!_isPreviewMode)
            {
                var y = rect.Y + (rect.Height / 2) - (_lineThickness / 2);
                Gfx.DrawLine(_splitPen, rect.Left, y, rect.Right, y);
            }
            else
            {
                // Applying the custom thickness to the preview mode as well
                var y = rect.Y + (rect.Height / 2) - (_lineThickness / 2);
                Gfx.DrawLine(_splitPen, rect.Left, y, rect.Right, y);
            }
        }
    }
}