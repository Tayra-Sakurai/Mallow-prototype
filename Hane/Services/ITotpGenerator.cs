using Hane.Constants;
using System;
using System.Collections.Generic;
using System.Text;

namespace Hane.Services
{
    public interface ITotpGenerator
    {
        uint GenerateTotp(byte[] key, int length, AlgoName algo);
    }
}
