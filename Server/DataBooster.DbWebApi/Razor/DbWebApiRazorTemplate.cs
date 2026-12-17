// Copyright (c) 2015 Abel Cheng <abelcys@gmail.com> and other contributors.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// Repository:	https://github.com/DataBooster/DbWebApi

using System.Text.Encodings.Web;
using RazorEngineCore;

namespace DataBooster.DbWebApi.Razor
{
	/// <summary>
	/// Base class of compiled DbWebApi Razor templates. <c>@Model</c> is a <see cref="SerializableResponseData"/>
	/// (ResultSets, OutputParameters, ReturnValue), accessed dynamically as in DbWebApi 1.x.
	/// </summary>
	public class DbWebApiRazorTemplate : RazorEngineTemplateBase
	{
		public bool HtmlEncode { get; set; }

		public override void Write(object obj = null)
		{
			if (HtmlEncode && obj != null)
				base.Write(HtmlEncoder.Default.Encode(obj.ToString()));
			else
				base.Write(obj);
		}
	}
}
