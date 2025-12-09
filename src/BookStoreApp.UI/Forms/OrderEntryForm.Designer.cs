using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace BookStoreApp.UI.Forms
{
    public partial class OrderEntryForm : Form
    {
        private IContainer components = null;

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// Visual Studio will generate the actual controls when you create them.
        /// </summary>
        private void InitializeComponent()
        {
            panel1 = new Panel();
            SuspendLayout();
            // 
            // panel1
            // 
            panel1.BackColor = SystemColors.HotTrack;
            panel1.Location = new Point(63, 56);
            panel1.Name = "panel1";
            panel1.Size = new Size(1110, 53);
            panel1.TabIndex = 0;
            // 
            // OrderEntryForm
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1200, 800);
            Controls.Add(panel1);
            Name = "OrderEntryForm";
            Text = "Order Entry - BookStore POS";
            ResumeLayout(false);
        }

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }
        private Panel panel1;
    }
}
