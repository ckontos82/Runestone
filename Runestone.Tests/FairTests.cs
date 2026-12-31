using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Runestone.Tests;

public sealed class FairTests
{
    // Official Quicknet round 42 example. The synthetic snowflake precedes it by 4s.
    private const string Id = "1143925473542144000";
    private const string Signature = "95a9f9f5b231b7714de1553105d8ffdf3dcda24cfdb1e689319bccf79a9c8ce430a91b811fbfaf763900bc998b5d686a";
    private const string Randomness = "8ada64bae5c6c0f5540a6a13af56e663240edfbd2c76ac6a8f27671eb7259ce3";

    [Theory]
    [InlineData("fair d20 + 5 + d4 ADV",18,"d20+5+d4|adv|11,5,2|18")]
    [InlineData("fair d20+5 dis",17,"d20+5|dis|12,18|17")]
    [InlineData("fair 4D6kh3",13,"4d6kh3|normal|3,6,4,2|13")]
    public void ReproducibleAcrossRestarts(string input,int expected,string proof)
    {
        var request = FairRoll.Parse(Id,input);
        Assert.Equal(42,request.Round);
        var (result,receipt) = request.Draw(Randomness);
        Assert.Equal(expected,result.Total);
        Assert.Equal($"RS1|{Id}|42|{proof}",receipt);
        Assert.Equal(receipt,FairRoll.Parse(Id,input).Draw(Randomness).Receipt);
    }

    [Fact]
    public void CrossesBlockBoundaryAndRejectsOutOfRangeWord()
    {
        var request=FairRoll.Parse(Id,"fair 100d1000");
        Assert.Equal(47743,request.Draw(Randomness).Result.Total);
        Assert.Throws<InvalidDataException>(()=>request.Draw("bad"));
    }

    [Fact]
    public void FutureRoundForEveryMillisecondOfPeriod()
    {
        for(long i=0;i<3000;i++)
        {
            long time=FairRoll.Genesis+120000+i;
            string id=(((time-1420070400000)<<22)+123).ToString();
            var q=FairRoll.Parse(id,"fair d20");
            Assert.InRange(q.Due-time,3000,5999);
            Assert.Equal(i==0?42:43,q.Round);
        }
    }

    [Theory]
    [InlineData("fair 1 2d6")] [InlineData("fair d20 adv dis")] [InlineData("fair d8 adv")]
    [InlineData("fair d20|secret")] [InlineData("fair d20\nadv")] [InlineData("fair d20+5 #1")]
    public void BadRequestsNeverDraw(string text) => Assert.Throws<FormatException>(()=>FairRoll.Parse(Id,text));

    private sealed class Relay(string mode) : HttpMessageHandler
    {
        public int Calls;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken ct)
        {
            Calls++;
            Assert.Null(req.Headers.Authorization);
            Assert.Equal($"/{Quicknet.Chain}/public/42",req.RequestUri!.AbsolutePath);
            bool first=req.RequestUri.Host=="api.drand.sh";
            if((mode=="one"&&!first)||(mode=="two"&&first))
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
            var sig=mode=="conflict"&&first ? new string('0',96) : Signature;
            var digest=Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(Convert.FromHexString(sig)));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content=JsonContent.Create(new {
                signature=sig, randomness=mode=="bad"?"invalid":digest,round=mode=="wrong"?41:42 }) });
        }
    }

    [Theory]
    [InlineData("conflict")] [InlineData("wrong")] [InlineData("bad")]
    public async Task RefuseInvalidBeacons(string mode)
    {
        using var http=new HttpClient(new Relay(mode));
        await Assert.ThrowsAsync<InvalidDataException>(()=>new Quicknet(http).CrossCheck(42,default));
    }

    [Fact]
    public async Task OneAnswerInsufficient()
    {
        using var http=new HttpClient(new Relay("one"));
        Assert.Null(await new Quicknet(http).CrossCheck(42,default));
    }

    private sealed class Discord : HttpMessageHandler
    {
        public JsonElement Posted;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken ct)
        {
            Assert.Equal("/channels/33/messages",req.RequestUri!.AbsolutePath);
            Assert.Equal("Bot fake",req.Headers.Authorization?.ToString());
            Posted=await req.Content!.ReadFromJsonAsync<JsonElement>(ct);
            return new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(new {})};
        }
    }

    [Theory]
    [InlineData("two",true)] [InlineData("conflict",false)]
    public async Task OnlyOriginalHumanMessageCanTriggerAndNoLocalReroll(string mode,bool success)
    {
        var relay=new Relay(mode);
        var discord=new Discord();
        using var http=new HttpClient(discord){BaseAddress=new Uri("https://discord.com/")};
        using var publicHttp=new HttpClient(relay);
        var api=new DiscordApi(http,"fake","22",new Roller(_=>throw new Exception()),new Quicknet(publicHttp));
        JsonElement Msg(string prefix="<@11>",bool bot=false,string? edit=null,string guild="22") =>
            JsonSerializer.SerializeToElement(new { id=Id,type=0,author=new { id="99",bot },
                edited_timestamp=edit,guild_id=guild,channel_id="33",content=prefix+" fair d20+5+d4 adv" });
        await api.FairAsync(Msg(bot:true),"11",default);
        await api.FairAsync(Msg(edit:"edited"),"11",default);
        await api.FairAsync(Msg(guild:"44"),"11",default);
        await api.FairAsync(Msg("<@12>"),"11",default);
        Assert.Equal(0,relay.Calls);
        await api.FairAsync(Msg(),"11",default);
        Assert.Equal(3,relay.Calls);
        Assert.Equal(Id,discord.Posted.GetProperty("nonce").GetString());
        var embed=discord.Posted.GetProperty("embeds")[0];
        if(success) Assert.Equal($"\u0060RS1|{Id}|42|d20+5+d4|adv|11,5,2|18\u0060",embed.GetProperty("fields")[0].GetProperty("value").GetString());
        else Assert.Contains("pending",embed.GetProperty("title").GetString());
    }
}
