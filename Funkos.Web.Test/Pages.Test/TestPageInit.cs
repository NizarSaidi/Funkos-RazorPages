namespace Funkos.Web.Test.Pages.Test;

[TestFixture]
public class TestPageInit : PageTest
{
    private const string Url = "http://localhost:5245/";
    
    [Test]
    public async Task Portada_Carga_MuestraElTitulo()
    {
        await Page.GotoAsync(Url);

        await Expect(Page.Locator("#lista")).ToHaveTextAsync("Lista de Funkos");
    }
}