using System;
using System.Collections.Generic;
using System.Text;

namespace Hane.Services
{
    public interface IProtectedDataService
    {
        Task<byte[]> ProtectAsync(byte[] plainText);
        Task<byte[]> UnprotectAsync(byte[] cipher);
    }
}
