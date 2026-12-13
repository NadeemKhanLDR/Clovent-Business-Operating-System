using System.Runtime.ExceptionServices;
using Clovent.Desktop.Catalog.Categories;
using DevExpress.XtraEditors;
using Xunit;

namespace Clovent.Desktop.Tests.Catalog;

public sealed class ProductCategoryEditFormTests
{
    [Fact]
    public void NewAndEditCategoryExposeAnEditableName()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var create = new ProductCategoryEditForm("New Category", []);
                var newName = Assert.IsType<TextEdit>(Assert.Single(create.Controls.Find("_nameEdit", true)));
                Assert.True(newName.Enabled);
                Assert.True(newName.TabStop);
                Assert.False(newName.Properties.ReadOnly);
                newName.Text = "  QA Bread  ";
                Assert.Equal("QA Bread", create.NameValue);

                using var edit = new ProductCategoryEditForm("Edit Category", [], name: create.NameValue);
                var editName = Assert.IsType<TextEdit>(Assert.Single(edit.Controls.Find("_nameEdit", true)));
                Assert.Equal("QA Bread", editName.Text);
                editName.Text = "QA Breads and Sides";
                Assert.Equal("QA Breads and Sides", edit.NameValue);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null)
            ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
