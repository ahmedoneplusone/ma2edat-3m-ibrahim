// Taptic feedback for the game (Maeda.Haptics). Kinds: 0 light, 1 medium, 2 success, 3 fail.
#import <UIKit/UIKit.h>

extern "C" void MaedaHaptic(int kind)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        if (kind == 0 || kind == 1)
        {
            UIImpactFeedbackGenerator *g = [[UIImpactFeedbackGenerator alloc]
                initWithStyle:(kind == 0 ? UIImpactFeedbackStyleLight : UIImpactFeedbackStyleMedium)];
            [g impactOccurred];
        }
        else
        {
            UINotificationFeedbackGenerator *g = [[UINotificationFeedbackGenerator alloc] init];
            [g notificationOccurred:(kind == 2 ? UINotificationFeedbackTypeSuccess : UINotificationFeedbackTypeError)];
        }
    });
}
