using System;
using System.Collections.Generic;
using System.Text;

namespace FinanceTracker.Application.Common.Exceptions;

public class NotFoundException(string entityName, object key)
    : Exception($"{entityName} ({key}) bulunamadı.");
