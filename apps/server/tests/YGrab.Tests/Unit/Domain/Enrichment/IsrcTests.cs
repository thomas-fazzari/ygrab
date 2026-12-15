// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Tests.Unit.Domain.Enrichment;

public sealed class IsrcTests
{
    [Theory]
    [InlineData("USRC1760783")]
    [InlineData("USRC176078390")]
    [InlineData("usrc17607839")]
    public void A_code_of_another_length_or_with_lowercase_letters_is_refused(string value) =>
        Isrc.Create(value).ShouldFail();
}
