export type Role = 'Admin' | 'Manager' | 'Guard' | 'Student';
export interface User { id: string; username: string; fullName: string; role: Role; isLocked?: boolean }
export interface AuthResult { accessToken: string; refreshToken: string; user: User }
export interface Paged<T> { items: T[]; total: number; page: number; pageSize: number }
export interface Building { id: string; code: string; name: string; genderPolicy: string; curfewTime: string }
export interface Room { id: string; buildingId: string; buildingName: string; roomNumber: string; maxCapacity: number; currentOccupancy: number; genderType: string; monthlyRentFee: number; status: string }
export interface Student { id: string; studentCode: string; fullName: string; gender: string; faculty: string; phone: string; citizenId: string }
export interface Contract { id: string; contractCode: string; studentId: string; studentCode: string; studentName: string; roomId: string; roomName: string; startDate: string; endDate: string; depositAmount: number; status: string }
export interface Reading { id: string; roomName: string; billingMonth: string; electricOld: number; electricNew: number; waterOld: number; waterNew: number }
export interface Tariff { id: string; type: string; effectiveFrom: string; tierOrder: number; upTo: number | null; unitPrice: number }
export interface Share { studentId: string; studentName: string; days: number; amount: number; paidAmount: number }
export interface Bill { id: string; roomName: string; billingMonth: string; electricAmount: number; waterAmount: number; penaltyAmount: number; totalAmount: number; paidAmount: number; dueDate: string; status: string; shares: Share[] }
export interface MyQr { studentName: string; studentCode: string; roomName: string; token: string; pngBase64: string; expiresAt: string }
export interface ScanResult { studentName: string; studentCode: string; roomName: string; direction: string; scannedAt: string; isLateCurfew: boolean }
export interface GateLog { id: string; studentName: string; studentCode: string; direction: string; scannedAt: string; isLateCurfew: boolean }
export interface AuditLog { id: string; username: string; action: string; entityId: string; data: string; createdAt: string }
export interface Dashboard { occupancy: { building: string; occupied: number; capacity: number }[]; money: { month: string; collected: number; outstanding: number }[]; topLate: { studentCode: string; studentName: string; count: number }[] }
