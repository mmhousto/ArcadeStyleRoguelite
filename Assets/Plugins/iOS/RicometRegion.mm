// Region lookups for AdConsent (Ricomet): whether to ask for ad consent before ads start.
#import <Foundation/Foundation.h>
#import <StoreKit/StoreKit.h>

static char* RicometCopyString(NSString* value)
{
    const char* utf8 = [(value ?: @"") UTF8String];
    char* copy = (char*)malloc(strlen(utf8) + 1);
    strcpy(copy, utf8);
    return copy;
}

extern "C"
{
    // Two-letter region from the device's Language & Region settings, e.g. "DE".
    char* _Ricomet_DeviceRegion()
    {
        return RicometCopyString([[NSLocale currentLocale] objectForKey:NSLocaleCountryCode]);
    }

    // Three-letter App Store country, e.g. "DEU". Empty if StoreKit doesn't know it yet.
    char* _Ricomet_StorefrontCountry()
    {
        if (@available(iOS 13, *))
        {
            SKStorefront* storefront = [[SKPaymentQueue defaultQueue] storefront];
            return RicometCopyString(storefront.countryCode);
        }
        return RicometCopyString(@"");
    }
}
