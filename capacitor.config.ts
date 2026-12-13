import type { CapacitorConfig } from '@capacitor/cli'
const config: CapacitorConfig = {
  plugins: {NativePurchases:{autoFinishTransactions:false}},
  appId: 'com.aw.ma2edat3mibrahim',
  appName: 'عربية عم إبراهيم',
  webDir: 'dist',
  backgroundColor: '#139eb9',
  ios: { contentInset: 'never', scrollEnabled: false },
  android: { backgroundColor: '#139eb9' },
}
export default config
