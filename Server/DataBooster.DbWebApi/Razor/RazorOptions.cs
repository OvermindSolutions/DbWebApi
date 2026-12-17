// Copyright (c) 2015 Abel Cheng <abelcys@gmail.com> and other contributors.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// Repository:	https://github.com/DataBooster/DbWebApi

namespace DataBooster.DbWebApi.Razor
{
	/// <summary>How values written with @expression are encoded.</summary>
	public enum RazorEncoding
	{
		/// <summary>Written as-is (the DbWebApi default).</summary>
		Raw,
		/// <summary>HTML-encoded.</summary>
		Html
	}

	/// <summary>Template language. Only C# Razor is available on modern .NET (VB.NET Razor was dropped).</summary>
	public enum RazorLanguage
	{
		CSharp
	}
}
