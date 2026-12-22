export type Role = 'Customer' | 'Professional' | 'Admin';

export interface ProfileInfo {
  id: string;
  createdAt: string;
  updatedAt: string;
}

export interface Account {
  userId: string;
  fullName: string;
  email: string;
  phoneNumber: string;
  roles: Role[];
  customerProfile: ProfileInfo | null;
  professionalProfile: (ProfileInfo & { isVerified: boolean }) | null;
}

export interface TokenResponse {
  accessToken: string;
  expiresAt: string;
  user: Account;
}

export interface Registration {
  fullName: string;
  email: string;
  phoneNumber: string;
  password: string;
  confirmPassword: string;
  accountType: 'Customer' | 'Professional';
}
