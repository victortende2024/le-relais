import { api } from "./client";

export type LoginResponse = {
  accessToken: string;
  accessTokenExpiresAt: string;
  refreshToken: string;
  tenantId: string;
  role: string;
};

export type Me = {
  userId: string;
  email: string;
  fullName: string;
  tenantId: string;
  tenantName: string;
  role: string;
  capabilities: number;
  countryCode: string;
  baseCurrency: string;
};

export async function login(email: string, password: string): Promise<LoginResponse> {
  const { data } = await api.post<LoginResponse>("/auth/login", { email, password });
  return data;
}

export async function register(payload: {
  email: string;
  password: string;
  fullName: string;
  companyName: string;
  companySlug: string;
  capabilities: number;
  countryCode: string;
  baseCurrency: string;
}) {
  const { data } = await api.post("/auth/register", payload);
  return data as { tenantId: string; userId: string; message: string };
}

export async function me(): Promise<Me> {
  const { data } = await api.get<Me>("/me");
  return data;
}