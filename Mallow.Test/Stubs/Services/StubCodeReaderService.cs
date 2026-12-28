// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Services;

namespace Mallow.Test.Stubs.Services
{
    public sealed class StubCodeReaderService : ICodeReaderService
    {
        private readonly Uri? resultUri;
        private readonly Exception? exceptionToThrow;

        public StubCodeReaderService(Uri resultUri)
        {
            this.resultUri = resultUri;
        }

        public StubCodeReaderService(Exception exceptionToThrow)
        {
            this.exceptionToThrow = exceptionToThrow;
        }

        public string? LastPath { get; private set; }

        public Task<Uri> GetFromFileAsync(string path)
        {
            LastPath = path;

            if (exceptionToThrow is not null)
            {
                return Task.FromException<Uri>(exceptionToThrow);
            }

            return Task.FromResult(resultUri!);
        }
    }
}

