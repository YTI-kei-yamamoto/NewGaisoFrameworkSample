using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ymd.Common.Postal;

namespace Ymd.Common.Postal.Tests
{
    [TestClass]
    public class PostalCodeDialogTests
    {
        private string _testdbPath;

        [TestInitialize]
        public void Setup()
        {
            _testdbPath = @"C:\Ymd\Data\PostalData.db";
        }

        [TestMethod]
        public void KanaIndexHelper_GetHeaderHiragana_Test()
        {
            Assert.AreEqual("あ", KanaIndexHelper.GetHeaderHiragana("ア", ""));
            Assert.AreEqual("か", KanaIndexHelper.GetHeaderHiragana("ガ", ""));
            Assert.AreEqual("", KanaIndexHelper.GetHeaderHiragana("ア", "(下記以外)"));
        }

        [TestMethod]
        public void KanaIndexHelper_GetRowKey_Test()
        {
            Assert.AreEqual("あ", KanaIndexHelper.GetRowKey("ア", ""));
            Assert.AreEqual("か", KanaIndexHelper.GetRowKey("キ", ""));
            Assert.AreEqual("さ", KanaIndexHelper.GetRowKey("ス", ""));
            Assert.AreEqual("数", KanaIndexHelper.GetRowKey("1", ""));
            Assert.AreEqual(string.Empty, KanaIndexHelper.GetRowKey("ア", "(下記以外)"));
        }

        [TestMethod]
        public void PostalAddress_GetOutputAddress_Test()
        {
            var address = new PostalAddress(
                jisCode: "13103",
                postalCode: "1080023",
                prefectureKana: "トウキョウト",
                cityKana: "ミナトク",
                originalTownKana: "シバウラ",
                prefecture: "東京都",
                city: "港区",
                originalTown: "芝浦２～４丁目"
            );

            var parts1 = address.GetAddressParts(true);
            var parts2 = address.GetAddressParts(false);
            Assert.AreEqual("東京都港区芝浦", parts1.LockedBase);
            Assert.AreEqual("２～４丁目", parts1.EditableSuffix);
            Assert.AreEqual("港区芝浦", parts2.LockedBase);
            Assert.AreEqual("２～４丁目", parts2.EditableSuffix);

            //Assert.AreEqual("東京都港区芝浦", address.GetOutputAddress(true));
            //Assert.AreEqual("港区芝浦", address.GetOutputAddress(false));

            var address2 = new PostalAddress(
                jisCode: "05327",
                postalCode: "0184400",
                prefectureKana: "アキタケン",
                cityKana: "キタアキタグンカミコアニムラ",
                originalTownKana: "イカニケイサイガナイバアイ",
                prefecture: "秋田県",
                city: "北秋田郡上小阿仁村",
                originalTown: "以下に掲載がない場合"
            );

            var parts3 = address2.GetAddressParts(true);
            var parts4 = address2.GetAddressParts(false);
            Assert.AreEqual("秋田県北秋田郡上小阿仁村", parts3.LockedBase);
            Assert.AreEqual("", parts3.EditableSuffix);
            Assert.AreEqual("北秋田郡上小阿仁村", parts4.LockedBase);
            Assert.AreEqual("", parts4.EditableSuffix);

            //Assert.AreEqual("秋田県北秋田郡上小阿仁村", address2.GetOutputAddress(true));
            //Assert.AreEqual("北秋田郡上小阿仁村", address2.GetOutputAddress(false));
            //Assert.AreEqual("(下記以外)", address2.DisplayTown);
        }

        [TestMethod]
        [Ignore("Requires valid PostalData.mdb at _testMdbPath")]
        public void DataAccess_SearchByPostalCode_Test()
        {
            if (!File.Exists(_testdbPath)) Assert.Inconclusive("Test MDB not found.");
            
            var da = new PostalDataAccess(_testdbPath);
            var results = da.SearchByPostalCode("1080023", false);
            
            Assert.IsTrue(results.Count > 0);
            Assert.AreEqual("東京都", results[0].Prefecture);
            Assert.AreEqual("港区", results[0].City);
        }
    }
}